using Microsoft.Extensions.DependencyInjection;
using VibeRe.Client.Infrastructure.Adapters;

namespace VibeRe.Client.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddVibeReClient(this IServiceCollection services, string databasePath)
    {
        services.AddSingleton(NativeClientPlatform.Capabilities);
        services.AddSingleton<IClientConfigurationStore>(new ClientConnectionDatabase(databasePath));
        services.AddSingleton<IServerConnectionManager, ServerConnectionManager>();
        services.AddSingleton<IServerConnector, ServerConnector>();
        services.AddSingleton<IServerReadinessProbe, ServerReadinessProbe>();
        services.AddSingleton<ILocalServerProcess, LocalServerProcess>();
        services.AddSingleton<ILocalServerLauncher, LocalServerLauncher>();
        services.AddTransient<ConnectionSettingsViewModel>();
        return services;
    }
}
