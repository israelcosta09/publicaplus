using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public static class DomainEndpointExtensions
{
    public const string FormattedEntityItemKey = "__PublicaPlus_FormattedEntity";

    public static RouteHandlerBuilder WithDomainInput<TEntity>(this RouteHandlerBuilder builder)
        where TEntity : class
    {
        return builder.AddEndpointFilter(async (invocationContext, next) =>
        {
            var httpContext = invocationContext.HttpContext;
            var (entity, errors) = await EntityInputFormatter.ReadAndConstructAsync(
                typeof(TEntity),
                httpContext,
                httpContext.RequestAborted);

            if (entity is null || errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            httpContext.Items[FormattedEntityItemKey] = entity;
            return await next(invocationContext);
        });
    }

    public static TEntity GetFormattedEntity<TEntity>(this HttpContext httpContext)
        where TEntity : class
    {
        return (TEntity)httpContext.Items[FormattedEntityItemKey]!;
    }
}
