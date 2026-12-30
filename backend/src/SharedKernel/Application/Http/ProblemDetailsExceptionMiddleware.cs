using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PublicaPlus.SharedKernel.Application.Http;

public sealed class ProblemDetailsExceptionMiddleware(
    RequestDelegate next,
    ILogger<ProblemDetailsExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    public const string ProblemJsonContentType = "application/problem+json";

    public static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                logger.LogWarning(
                    exception,
                    "Response already started; cannot write RFC 9457 Problem Details for {Path}.",
                    context.Request.Path);
                throw;
            }

            var problem = MapExceptionToProblemDetails(context, exception, environment.IsDevelopment());

            if (problem.Status >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(
                    exception,
                    "Unhandled exception mapped to HTTP {Status} for {Method} {Path}.",
                    problem.Status,
                    context.Request.Method,
                    context.Request.Path);
            }
            else
            {
                logger.LogWarning(
                    exception,
                    "Request error mapped to HTTP {Status} for {Method} {Path}: {Detail}",
                    problem.Status,
                    context.Request.Method,
                    context.Request.Path,
                    problem.Detail);
            }

            context.Response.Clear();
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            context.Response.ContentType = ProblemJsonContentType;

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(problem, SerializerOptions),
                context.RequestAborted);
        }
    }

    public static ProblemDetails MapExceptionToProblemDetails(
        HttpContext context,
        Exception exception,
        bool includeInternalDetail)
    {
        var (status, typeSlug, title, detail) = exception switch
        {
            ArgumentOutOfRangeException argRange => (
                StatusCodes.Status400BadRequest,
                "validation-error",
                "One or more validation errors occurred.",
                argRange.Message),
            ArgumentException arg => (
                StatusCodes.Status400BadRequest,
                "validation-error",
                "One or more validation errors occurred.",
                arg.Message),
            UnauthorizedAccessException unauthorized => (
                StatusCodes.Status401Unauthorized,
                "unauthorized",
                "Authentication is required or invalid.",
                string.IsNullOrWhiteSpace(unauthorized.Message)
                    ? "The request could not be authorized."
                    : unauthorized.Message),
            KeyNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "not-found",
                "The requested resource was not found.",
                string.IsNullOrWhiteSpace(notFound.Message)
                    ? "The requested resource does not exist."
                    : notFound.Message),
            InvalidOperationException conflict => (
                StatusCodes.Status409Conflict,
                "conflict",
                "The request could not be completed due to a conflict.",
                conflict.Message),
            _ => (
                StatusCodes.Status500InternalServerError,
                "internal-server-error",
                "An unexpected error occurred.",
                includeInternalDetail
                    ? exception.Message
                    : "An internal server error occurred while processing the request.")
        };

        var problem = new ProblemDetails
        {
            Type = $"https://publicaplus.dev/problems/{typeSlug}",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = context.Request.Path.Value ?? "/"
        };

        problem.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;
        problem.Extensions["timestamp"] = DateTimeOffset.UtcNow;

        return problem;
    }
}
