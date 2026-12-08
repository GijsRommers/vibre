namespace VibeRe.Client.Infrastructure.Configuration;

public sealed class ServerConnector(IClientConfigurationStore configurations, ILocalServerLauncher launcher,
    IServerReadinessProbe probe) : IServerConnector
{
    public async Task ConnectAsync(ServerConnection expectedServer, CancellationToken cancellationToken = default)
    {
        var configuration = await configurations.LoadAsync(cancellationToken);
        var server = configuration.Servers.FirstOrDefault(item => item.Id == expectedServer.Id);
        if (server is null || ServerAddress.Normalize(server.Address) != ServerAddress.Normalize(expectedServer.Address))
            throw new InvalidOperationException("The server settings changed. Refresh the saved servers and try again.");

        if (configuration.ServerRequired) await launcher.EnsureRunningAsync(server, cancellationToken);
        var origin = new Uri(ServerAddress.Normalize(server.Address));
        if (!await probe.IsReadyAsync(origin, cancellationToken))
            throw new InvalidOperationException($"No compatible vibre server responded at {server.Address}.");
    }
}
