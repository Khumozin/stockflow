using System.Net;
using System.Text.Json;
using StockFlow.Bff.Clients;

namespace StockFlow.Bff.Middlewares;

public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (DownstreamException ex)
        {
            // Pass the downstream error through unchanged: Angular knows a single error envelope.
            await WriteAsync(httpContext, ex.StatusCode, ex.Body);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogError(ex, "Downstream service unavailable for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            await WriteAsync(httpContext, HttpStatusCode.BadGateway, Serialize("DownstreamUnavailable", "A required service is unavailable."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            await WriteAsync(httpContext, HttpStatusCode.InternalServerError, Serialize("Failure", "An unexpected error occurred."));
        }
    }

    private static string Serialize(string type, string message) =>
        JsonSerializer.Serialize(new ErrorDetails { ErrorType = type, ErrorMessage = message }, JsonOptions);

    private static async Task WriteAsync(HttpContext httpContext, HttpStatusCode status, string body)
    {
        if (httpContext.Response.HasStarted)
        {
            return;
        }

        httpContext.Response.Clear();
        httpContext.Response.StatusCode = (int)status;
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsync(body);
    }
}
