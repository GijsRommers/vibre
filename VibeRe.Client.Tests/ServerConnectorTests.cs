using VibeRe.Client.Application.Configuration;
using VibeRe.Client.Infrastructure.Adapters;
using VibeRe.Client.Infrastructure.Configuration;

namespace VibeRe.Client.Tests;

public sealed class ServerConnectorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "vibere-connector-" + Guid.NewGuid());

    [Fact]
    public async Task ExplicitOptionalConnectionChecksReadinessWithoutLaunchingLocalServer()
    {
        var store = new ClientConnectionDatabase(Path.Combine(_directory, "client.db"));
        var connections = new ServerConnectionManager(store);
        var configuration = await connections.SetServerRequiredAsync(false);
        var server = configuration.Find();
        Assert.True(server.StartLocally);
        var probe = new ReadinessProbe(ready: true);

        await new ServerConnector(store, new UnusedLauncher(), probe).ConnectAsync(server);

        Assert.Equal(new Uri(server.Address), probe.Origin);
        Assert.False((await store.LoadAsync()).ServerRequired);
    }

    [Fact]
    public async Task StaleServerProfileIsRejectedBeforeCheckingReadiness()
    {
        var store = new ClientConnectionDatabase(Path.Combine(_directory, "client.db"));
        var manager = new ServerConnectionManager(store);
        var original = (await manager.AddAsync("work", "https://old.example")).Find("work");
        await manager.UpdateAddressAsync("work", "https://new.example");
        var probe = new ReadinessProbe(ready: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new ServerConnector(store, new UnusedLauncher(), probe).ConnectAsync(original));
        Assert.Null(probe.Origin);
    }

    [Fact]
    public async Task RemoteReadinessCheckDoesNotChangeTheSelectedServer()
    {
        var store = new ClientConnectionDatabase(Path.Combine(_directory, "client.db"));
        var manager = new ServerConnectionManager(store);
        await manager.SetServerRequiredAsync(false);
        var server = (await manager.AddAsync("work", "https://work.example")).Find("work");
        var probe = new ReadinessProbe(ready: false);
        var connector = new ServerConnector(store, new UnusedLauncher(), probe);

        await Assert.ThrowsAsync<InvalidOperationException>(() => connector.ConnectAsync(server));
        Assert.Equal(new Uri(server.Address), probe.Origin);
        Assert.Equal("local", (await store.LoadAsync()).ActiveServer);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private sealed class ReadinessProbe(bool ready) : IServerReadinessProbe
    {
        public Uri? Origin { get; private set; }

        public Task<bool> IsReadyAsync(Uri uri, CancellationToken cancellationToken = default)
        {
            Origin = uri;
            return Task.FromResult(ready);
        }

        public Task<bool> IsListeningAsync(Uri uri, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class UnusedLauncher : ILocalServerLauncher
    {
        public Task EnsureRunningAsync(ServerConnection server, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("This connection must not attempt local server startup.");
    }
}
