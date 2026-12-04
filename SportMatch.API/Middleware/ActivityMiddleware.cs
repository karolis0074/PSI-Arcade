using SportMatch.API.Monitoring;

namespace SportMatch.API.Middleware;

public class ActivityMiddleware
{
    private readonly RequestDelegate _next;

    public ActivityMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IActiveUserTracker activeUserTracker)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var username = context.User.Identity.Name;
            if (!string.IsNullOrEmpty(username))
            {
                activeUserTracker.Heartbeat(username);
            }
        }

        await _next(context);
    }
}