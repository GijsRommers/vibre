using VibeRe.Server;
using VibeRe.Lifecycle;
using Microsoft.AspNetCore.RateLimiting;
using System.Globalization;
using System.Threading.RateLimiting;
using VibeRe.Contracts;
using VibeRe.Server.Services;

// A manually started or remote server has no managed registration or shutdown IPC.
// Register before migrations/startup so an update can account for a server still starting.
using var managedServer = ManagedServerRegistration.TryCreateFromEnvironment();
// Managed launches already hold the installation gate until registration. Direct launches
// must check it themselves so a manually started bundled server cannot race replacement.
if (managedServer is null)
    ManagedServerShutdownGuard.EnsureUnmanagedServerCanStart(AppContext.BaseDirectory);

// Managed clients can launch from any directory. Keep shipped settings beside the host,
// while still allowing a separate configuration directory.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = Environment.GetEnvironmentVariable("ASPNETCORE_CONTENTROOT") ?? AppContext.BaseDirectory
});

if (string.IsNullOrEmpty(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5067");
// Keep credentials and ephemeral transport identifiers out of request logs.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting", LogLevel.Warning);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 64 * 1024);
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        return ValueTask.CompletedTask;
    };
    options.AddFixedWindowLimiter("pair-begin", policy =>
    { policy.PermitLimit = 10; policy.Window = TimeSpan.FromMinutes(1); policy.QueueLimit = 0; });
    options.AddFixedWindowLimiter("pair-redeem", policy =>
    { // Accommodate every pending pairing (32) polling every two seconds, with headroom.
      policy.PermitLimit = 2048; policy.Window = TimeSpan.FromMinutes(1); policy.QueueLimit = 0; });
});
builder.Services.AddVibeReServices(builder.Configuration);
if (managedServer is not null)
{
    builder.Services.AddSingleton(managedServer);
    builder.Services.AddHostedService<ManagedServerLifetime>();
}
var app = builder.Build();

await app.ApplyMigrationsAsync();

app.UseMiddleware<TailscaleServeMiddleware>();
app.UseMiddleware<ServerAccessMiddleware>();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
    await next(context);
});
app.MapDeviceAccess();
// Public readiness lets clients identify the server before pairing.
app.MapGet(ServerProtocol.ReadinessPath, () => new
{
    application = "vibe-re", protocolVersion = ServerProtocol.Version, transport = ServerProtocol.Transport
});

app.Run();

public partial class Program;
