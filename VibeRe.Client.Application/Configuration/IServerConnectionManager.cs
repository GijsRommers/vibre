namespace VibeRe.Client.Application.Configuration;

public interface IServerConnectionManager
{
    Task<ClientConfiguration> LoadAsync(CancellationToken cancellationToken = default);
    Task<ClientConfiguration> AddAsync(string name, string address, CancellationToken cancellationToken = default, bool startLocally = false);
    Task<ClientConfiguration> SelectAsync(string name, CancellationToken cancellationToken = default);
    Task<ClientConfiguration> RemoveAsync(string name, CancellationToken cancellationToken = default);
    Task<ClientConfiguration> UpdateAddressAsync(string name, string address, CancellationToken cancellationToken = default);
    Task<ClientConfiguration> SetServerRequiredAsync(bool required, CancellationToken cancellationToken = default);
    Task<ClientConfiguration> SetLocalStartupAsync(string name, bool enabled, CancellationToken cancellationToken = default);
}
