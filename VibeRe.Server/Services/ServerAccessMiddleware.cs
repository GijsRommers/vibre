namespace VibeRe.Server.Services;

// Reject unsafe connections before rate limiting the device access API.
public sealed class ServerAccessMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments(DeviceAccessEndpoints.RoutePrefix, StringComparison.OrdinalIgnoreCase) &&
            !ClientAccessPolicy.IsSafeConnection(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }
}
