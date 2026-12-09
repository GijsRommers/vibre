using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VibeRe.Client.Application.Configuration;

namespace VibeRe.Client.Application;

public partial class ConnectionSettingsViewModel(
    IServerConnectionManager connections,
    IServerConnector connector,
    ClientCapabilities capabilities) : ObservableObject
{
    private bool _applying;
    private CancellationTokenSource? _operation;
    public ObservableCollection<ServerConnection> Servers { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveServerCommand), nameof(SaveAddressCommand), nameof(RefreshCommand))]
    [NotifyPropertyChangedFor(nameof(CanStartLocally))]
    private ServerConnection? _selectedServer;

    [ObservableProperty] private string _newServerName = "";
    [ObservableProperty] private string _newServerAddress = "https://";
    [ObservableProperty] private string _serverAddress = "";
    [ObservableProperty] private string _status = "Select a server to connect.";
    [ObservableProperty] private bool _showServerSettings;
    [ObservableProperty] private bool _startLocalServer;
    [ObservableProperty] private bool _serverRequired = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddServerCommand), nameof(RemoveServerCommand), nameof(SaveAddressCommand), nameof(RefreshCommand))]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    private bool _isBusy;

    public bool CanEdit => !IsBusy;
    public bool CanStartLocally => capabilities.SupportsLocalServer &&
        SelectedServer is { } server && global::VibeRe.Client.Application.ServerAddress.IsLoopback(server.Address);
    private bool CanConnect() => !IsBusy && SelectedServer is not null;

    public Task InitializeAsync() => UpdateAsync(connections.LoadAsync);
    public void CancelPending() => _operation?.Cancel();

    partial void OnSelectedServerChanged(ServerConnection? value)
    {
        ServerAddress = value?.Address ?? "";
        StartLocalServer = value?.StartLocally ?? false;
        if (_applying) return;
        if (value is null)
        {
            CancelPending();
            Status = "Select a server to connect.";
            return;
        }
        _ = RunAsync(async ct =>
        {
            await connections.SelectAsync(value.Name, ct);
            await RefreshCoreAsync(ct, automatic: true);
        });
    }

    partial void OnStartLocalServerChanged(bool value)
    {
        if (_applying || SelectedServer is null || SelectedServer.StartLocally == value) return;
        _ = UpdateAsync(ct => connections.SetLocalStartupAsync(SelectedServer.Name, value, ct));
    }

    partial void OnServerRequiredChanged(bool value)
    {
        if (_applying) return;
        _ = UpdateAsync(ct => connections.SetServerRequiredAsync(value, ct));
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task AddServerAsync() => UpdateAsync(async ct =>
    {
        var name = NewServerName.Trim();
        await connections.AddAsync(name, NewServerAddress, ct);
        var configuration = await connections.SelectAsync(name, ct);
        ct.ThrowIfCancellationRequested();
        NewServerName = "";
        NewServerAddress = "https://";
        return configuration;
    });

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private Task RemoveServerAsync() => UpdateAsync(ct => connections.RemoveAsync(SelectedServer!.Name, ct));

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private Task SaveAddressAsync() => UpdateAsync(ct => connections.UpdateAddressAsync(SelectedServer!.Name, ServerAddress, ct));

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private Task RefreshAsync() => RunAsync(ct => RefreshCoreAsync(ct, automatic: false));

    [RelayCommand]
    private void Cancel() => CancelPending();

    [RelayCommand]
    private void ToggleServerSettings() => ShowServerSettings = !ShowServerSettings;

    private async Task RefreshCoreAsync(CancellationToken ct, bool automatic)
    {
        ct.ThrowIfCancellationRequested();
        if (SelectedServer is not { } server)
        {
            Status = "Add a server to connect.";
            return;
        }
        if (automatic && !ServerRequired)
        {
            Status = "Automatic connection is off.";
            return;
        }

        Status = $"Connecting to {server.Name}…";
        await connector.ConnectAsync(server, ct);
        ct.ThrowIfCancellationRequested();
        Status = $"Connected to {server.Name}.";
    }

    private void Apply(ClientConfiguration config)
    {
        _applying = true;
        try
        {
            ServerRequired = config.ServerRequired;
            Servers.Clear();
            foreach (var server in config.Servers) Servers.Add(server);
            SelectedServer = config.ActiveServer is null ? null : config.Find();
        }
        finally
        {
            _applying = false;
        }
    }

    private Task UpdateAsync(Func<CancellationToken, Task<ClientConfiguration>> update) => RunAsync(async ct =>
    {
        var configuration = await update(ct);
        ct.ThrowIfCancellationRequested();
        Apply(configuration);
        await RefreshCoreAsync(ct, automatic: true);
    });

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        _operation?.Cancel();
        using var operation = new CancellationTokenSource();
        _operation = operation;
        IsBusy = true;
        try
        {
            await action(operation.Token);
        }
        catch (Exception e)
        {
            if (_operation == operation)
            {
                Status = e switch
                {
                    OperationCanceledException => "Canceled.",
                    ArgumentException or LocalServerStartupException or InvalidOperationException => e.Message,
                    _ => "Could not access saved server settings."
                };
            }
        }
        finally
        {
            if (_operation == operation)
            {
                _operation = null;
                IsBusy = false;
            }
        }
    }
}
