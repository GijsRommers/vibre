namespace VibeRe.Client.Application.Configuration;

public interface IServerConnector
{
    Task ConnectAsync(ServerConnection expectedServer, CancellationToken cancellationToken = default);
}
