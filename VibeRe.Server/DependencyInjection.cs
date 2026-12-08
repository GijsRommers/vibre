using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VibeRe.Server.Application.Access;
using VibeRe.Server.Infrastructure.Persistence;
using VibeRe.Server.Infrastructure.Persistence.Interceptors;
using VibeRe.Server.Services;

namespace VibeRe.Server;

internal static class DependencyInjection
{
    public static IServiceCollection AddVibeReServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDeviceSessionStore, DeviceSessionStore>();
        services.AddSingleton<DeviceAccessService>();
        services.AddSingleton<IDeviceAccessService>(sp => sp.GetRequiredService<DeviceAccessService>());
        services.AddSingleton<IDeviceSessionIssuer>(sp => sp.GetRequiredService<DeviceAccessService>());
        services.AddSingleton<ClientAccessPolicy>();
        services.AddSingleton<TimestampedEntityInterceptor>();

        services.AddDbContextFactory<VibeReDbContext>((sp, options) =>
        {
            options.UseSqlite(configuration.GetConnectionString("VibeRe") ?? DatabaseConnectionString());
            options.AddInterceptors(sp.GetRequiredService<TimestampedEntityInterceptor>());
        });

        return services;
    }

    // The database always lives in ~/.vibe-re; SQLite won't create the folder itself.
    private static string DatabaseConnectionString()
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".vibe-re");
        Directory.CreateDirectory(directory);

        return new SqliteConnectionStringBuilder { DataSource = Path.Combine(directory, "vibe-re.db") }.ToString();
    }
}
