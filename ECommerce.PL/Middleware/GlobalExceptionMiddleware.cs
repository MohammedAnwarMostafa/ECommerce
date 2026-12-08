using System.Diagnostics;
using ECommerce.BLL.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.PL.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        if (exception is ValidationException validationException)
        {
            _logger.LogWarning("Validation error (TraceId: {TraceId}): {Message}", traceId, validationException.Message);

            var errors = validationException.Errors.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value);

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed",
                Detail = validationException.Message,
                Instance = context.Request.Path
            };
            validationProblem.Extensions["traceId"] = traceId;
            validationProblem.Extensions["errorCode"] = "VALIDATION_ERROR";

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(validationProblem);
            return;
        }

        var (statusCode, errorCode, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "NOT_FOUND", "Resource Not Found"),
            BusinessRuleException => (StatusCodes.Status400BadRequest, "BUSINESS_RULE_VIOLATION", "Business Rule Violation"),
            UnauthorizedResourceException => (StatusCodes.Status403Forbidden, "FORBIDDEN", "Access Denied"),
            InsufficientStockException => (StatusCodes.Status409Conflict, "INSUFFICIENT_STOCK", "Insufficient Stock"),
            ReservationExpiredException => (StatusCodes.Status409Conflict, "RESERVATION_EXPIRED", "Reservation Expired"),
            ConflictException => (StatusCodes.Status409Conflict, "CONFLICT", "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "INTERNAL_SERVER_ERROR", "An unexpected error occurred")
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception (TraceId: {TraceId})", traceId);
        }
        else
        {
            _logger.LogWarning("Handled application exception {ErrorCode} (TraceId: {TraceId}): {Message}",
                errorCode, traceId, exception.Message);
        }

        var detail = statusCode == StatusCodes.Status500InternalServerError && !_environment.IsDevelopment()
            ? "An unexpected error occurred. Please try again later."
            : exception.Message;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["traceId"] = traceId;
        problem.Extensions["errorCode"] = errorCode;

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(problem);
    }
}
