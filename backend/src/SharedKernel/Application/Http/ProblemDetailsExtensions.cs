using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace PublicaPlus.SharedKernel.Application.Http;

public static class ProblemDetailsExtensions
{
    public static IServiceCollection AddPublicaPlusProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path.Value ?? "/";

                if (string.IsNullOrWhiteSpace(context.ProblemDetails.Type)
                    || context.ProblemDetails.Type.StartsWith("https://tools.ietf.org/", StringComparison.OrdinalIgnoreCase))
                {
                    var slug = context.ProblemDetails.Status switch
                    {
                        400 => "validation-error",
                        401 => "unauthorized",
                        403 => "forbidden",
                        404 => "not-found",
                        405 => "method-not-allowed",
                        409 => "conflict",
                        422 => "unprocessable-entity",
                        _ => "internal-server-error"
                    };

                    context.ProblemDetails.Type = $"https://publicaplus.dev/problems/{slug}";
                }

                context.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
                context.ProblemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;
            };
        });

        return services;
    }

    public static IApplicationBuilder UsePublicaPlusProblemDetails(this IApplicationBuilder app)
    {
        app.UseMiddleware<ProblemDetailsExceptionMiddleware>();
        app.UseStatusCodePages();
        return app;
    }
}
