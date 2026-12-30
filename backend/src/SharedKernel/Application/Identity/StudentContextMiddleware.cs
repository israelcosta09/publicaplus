using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.SharedKernel.Application.Identity;

public sealed class StudentContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, StudentContext studentContext)
    {
        var isAuthenticated = context.User.Identity?.IsAuthenticated == true;
        var requiresAuthorization = context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null;

        if (isAuthenticated || requiresAuthorization)
        {
            var clientId = context.User.FindFirst("azp")?.Value
                ?? context.User.FindFirst("client_id")?.Value;
            var isServiceAccount = string.Equals(clientId, "publicaplus-s2s", StringComparison.OrdinalIgnoreCase);

            var rawStudentId = isServiceAccount &&
                context.Request.Headers.TryGetValue("X-Student-Id", out var headerVal) &&
                !string.IsNullOrWhiteSpace(headerVal.FirstOrDefault())
                ? headerVal.FirstOrDefault()
                : context.User.FindFirst("sub")?.Value;

            if (!StudentId.TryParse(rawStudentId, out var studentId))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            studentContext.CurrentStudentId = studentId;
        }

        await next(context);
    }
}
