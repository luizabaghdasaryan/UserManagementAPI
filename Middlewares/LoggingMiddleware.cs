namespace UserManagementAPI.Middlewares;
public class LoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Log request method and path
        var method = context.Request.Method;
        var path = context.Request.Path;

        await _next(context);

        // Log response status code after pipeline execution
        var statusCode = context.Response.StatusCode;
        _logger.LogInformation("HTTP {Method} {Path} responded {StatusCode}", method, path, statusCode);
    }
}