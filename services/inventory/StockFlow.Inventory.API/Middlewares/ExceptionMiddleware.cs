using System.Net;
using System.Text.Json;
using StockFlow.Inventory.Application.Exceptions;

namespace StockFlow.Inventory.API.Middlewares;

public class ExceptionMiddleware
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
        catch (Exception ex)
        {
            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext httpContext, Exception ex)
    {
        var statusCode = HttpStatusCode.InternalServerError;
        var details = new ErrorDetails
        {
            ErrorType = "Failure",
            ErrorMessage = "An unexpected error occurred.",
        };

        switch (ex)
        {
            case ValidationException validationException:
                statusCode = HttpStatusCode.BadRequest;
                details.ErrorType = nameof(ValidationException);
                details.ErrorMessage = validationException.Message;
                details.Errors = validationException.Errors;
                break;
            case BadRequestException badRequestException:
                statusCode = HttpStatusCode.BadRequest;
                details.ErrorType = nameof(BadRequestException);
                details.ErrorMessage = badRequestException.Message;
                break;
            case NotFoundException notFoundException:
                statusCode = HttpStatusCode.NotFound;
                details.ErrorType = nameof(NotFoundException);
                details.ErrorMessage = notFoundException.Message;
                break;
            case ForbiddenException forbiddenException:
                statusCode = HttpStatusCode.Forbidden;
                details.ErrorType = nameof(ForbiddenException);
                details.ErrorMessage = forbiddenException.Message;
                break;
            case ConflictException conflictException:
                statusCode = HttpStatusCode.Conflict;
                details.ErrorType = nameof(ConflictException);
                details.ErrorMessage = conflictException.Message;
                break;
            default:
                // Never leak internals: log the exception, return a generic message.
                _logger.LogError(ex, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                break;
        }

        if (httpContext.Response.HasStarted)
        {
            throw ex;
        }

        httpContext.Response.Clear();
        httpContext.Response.StatusCode = (int)statusCode;
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsync(details.ToString());
    }
}
