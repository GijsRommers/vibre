namespace VibeRe.Client.Application.Configuration;

public sealed class ServerConnectionManager(IClientConfigurationStore configurations)
    : IServerConnectionManager
{
    public Task<ClientConfiguration> LoadAsync(CancellationToken cancellationToken = default) => configurations.LoadAsync(cancellationToken);

    public Task<ClientConfiguration> AddAsync(string name, string address, CancellationToken cancellationToken = default, bool startLocally = false)
    {
        name = ServerConnection.ValidateName(name);
        address = ServerAddress.Normalize(address);
        if (startLocally && !ServerAddress.IsLoopback(address)) throw new ArgumentException("Only loopback servers can be started locally.");
        return configurations.UpdateAsync(config =>
        {
            if (config.Servers.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("A server with that name already exists.");
            return Task.FromResult(config with
            {
                ActiveServer = config.ActiveServer ?? name,
                Servers = [.. config.Servers, new(Guid.NewGuid(), name, address, StartLocally: startLocally)]
            });
        }, cancellationToken);
    }

    public Task<ClientConfiguration> SelectAsync(string name, CancellationToken cancellationToken = default) =>
        configurations.UpdateAsync(config => Task.FromResult(config with { ActiveServer = config.Find(name).Name }), cancellationToken);

    public Task<ClientConfiguration> RemoveAsync(string name, CancellationToken cancellationToken = default) =>
        configurations.UpdateAsync(config =>
        {
            var server = config.Find(name);
            var remaining = config.Servers.Where(x => x.Id != server.Id).ToList();
            return Task.FromResult(config with
            {
                Servers = remaining,
                ActiveServer = string.Equals(config.ActiveServer, server.Name, StringComparison.OrdinalIgnoreCase)
                    ? remaining.FirstOrDefault()?.Name : config.ActiveServer
            });
        }, cancellationToken);

    public Task<ClientConfiguration> UpdateAddressAsync(string name, string address, CancellationToken cancellationToken = default)
    {
        address = ServerAddress.Normalize(address);
        return configurations.UpdateAsync(config =>
        {
            var server = config.Find(name);
            if (server.Address == address) return Task.FromResult(config);
            return Task.FromResult(config with { Servers = config.Servers.Select(x => x.Id == server.Id
                ? x with { Id = Guid.NewGuid(), Address = address,
                    StartLocally = x.StartLocally && ServerAddress.IsLoopback(address) } : x).ToList() });
        }, cancellationToken);
    }

    public Task<ClientConfiguration> SetServerRequiredAsync(bool required, CancellationToken cancellationToken = default) =>
        configurations.UpdateAsync(config => Task.FromResult(config with { ServerRequired = required }), cancellationToken);

    public Task<ClientConfiguration> SetLocalStartupAsync(string name, bool enabled, CancellationToken cancellationToken = default) =>
        configurations.UpdateAsync(config =>
        {
            var server = config.Find(name);
            if (enabled && !ServerAddress.IsLoopback(server.Address))
                throw new ArgumentException("Only loopback servers can be started locally.");
            return Task.FromResult(config with { Servers = config.Servers.Select(x => x.Id == server.Id
                ? x with { StartLocally = enabled } : x).ToList() });
        }, cancellationToken);
}
