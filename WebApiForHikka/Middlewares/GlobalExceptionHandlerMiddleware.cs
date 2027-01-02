using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace WebApiForHikka.WebApi.Middlewares;

public class GlobalExceptionHandlerMiddleware : IMiddleware
{
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

    public GlobalExceptionHandlerMiddleware(ILogger<GlobalExceptionHandlerMiddleware> logger)
    {
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogWarning(
                ex,
                "Invalid request argument or format while processing the request. TraceId: {TraceId}",
                traceId);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            var problemDetails = new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Instance = context.Request.Path,
                Detail = string.IsNullOrWhiteSpace(ex.Message)
                    ? $"Invalid request parameter, traceId: {traceId}"
                    : ex.Message
            };
            problemDetails.Extensions["traceId"] = traceId;

            await context.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }
        catch (Exception ex)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogError(
                ex,
                "An unhandled exception occurred while processing the request. TraceId: {TraceId}",
                traceId);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var problemDetails = new ProblemDetails
            {
                Title = "Internal Server Error",
                Status = StatusCodes.Status500InternalServerError,
                Instance = context.Request.Path,
                Detail = $"Internal server error occurred, traceId: {traceId}"
            };
            problemDetails.Extensions["traceId"] = traceId;

            await context.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: context.RequestAborted);
        }
    }
}