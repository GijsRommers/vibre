using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VibeRe.Server.Tests;

internal sealed class AccessTestServer : WebApplicationFactory<Program>
{
    private readonly string _temporaryDirectory = Path.Combine(Path.GetTempPath(), "vibere-server-test-" + Guid.NewGuid());
    private readonly string? _token;
    private readonly IPAddress? _remoteIp;

    public TestTimeProvider Clock { get; } = new();

    public AccessTestServer(string? token = "server-token", string? remoteIp = "127.0.0.1")
    {
        _token = token;
        _remoteIp = remoteIp is null ? null : IPAddress.Parse(remoteIp);
        Directory.CreateDirectory(_temporaryDirectory);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:VibeRe"] = $"Data Source={Path.Combine(_temporaryDirectory, "server.db")};Pooling=False",
            ["Server:AccessToken"] = _token,
            ["Logging:LogLevel:Default"] = "Warning"
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            // TestServer has no socket peer. Set it explicitly for local and remote requests.
            services.AddSingleton<IStartupFilter>(new RemoteIpFilter(_remoteIp));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_temporaryDirectory))
            Directory.Delete(_temporaryDirectory, true);
    }

    private sealed class RemoteIpFilter(IPAddress? remoteIp) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, continuation) =>
            {
                context.Connection.RemoteIpAddress = remoteIp;
                await continuation(context);
            });
            next(app);
        };
    }
}

internal sealed class TestTimeProvider : TimeProvider
{
    private long _ticks = DateTimeOffset.UtcNow.UtcTicks;
    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
    public void Advance(TimeSpan elapsed) => Interlocked.Add(ref _ticks, elapsed.Ticks);
}
