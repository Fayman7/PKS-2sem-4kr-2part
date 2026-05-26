using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Middleware;

public class OrderCompletionMiddleware
{
    private readonly RequestDelegate _next;

    public OrderCompletionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, OrderLifecycleService lifecycle)
    {
        await lifecycle.CompleteExpiredOrdersAsync(context.RequestAborted);
        await _next(context);
    }
}

public static class OrderCompletionMiddlewareExtensions
{
    public static IApplicationBuilder UseOrderCompletion(this IApplicationBuilder app) =>
        app.UseMiddleware<OrderCompletionMiddleware>();
}
