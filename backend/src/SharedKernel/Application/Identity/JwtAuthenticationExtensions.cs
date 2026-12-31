using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace PublicaPlus.SharedKernel.Application.Identity;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddPublicaPlusJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authority = configuration["Authentication:Authority"]
            ?? "http://localhost:8080/realms/publicaplus";
        var requireHttpsMetadata = configuration.GetValue("Authentication:RequireHttpsMetadata", false);
        var allowCloudflareTunnelIssuers = configuration.GetValue("Authentication:AllowCloudflareTunnelIssuers", true);

        var validIssuers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            authority.TrimEnd('/'),
            "http://localhost:8080/realms/publicaplus",
            "http://localhost:5173/realms/publicaplus",
            "http://192.168.0.14:8080/realms/publicaplus",
            "http://192.168.0.14:5173/realms/publicaplus"
        };

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority;
                options.RequireHttpsMetadata = requireHttpsMetadata;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = false,
                    ValidateIssuer = true,
                    ValidIssuers = validIssuers,
                    NameClaimType = "name",
                    RoleClaimType = "roles",
                    IssuerValidator = (issuer, securityToken, validationParameters) =>
                    {
                        var normalizedIssuer = issuer.TrimEnd('/');
                        if (validIssuers.Contains(normalizedIssuer))
                        {
                            return issuer;
                        }

                        if (allowCloudflareTunnelIssuers &&
                            Uri.TryCreate(normalizedIssuer, UriKind.Absolute, out var uri) &&
                            uri.Scheme == Uri.UriSchemeHttps &&
                            uri.Host.EndsWith(".trycloudflare.com", StringComparison.OrdinalIgnoreCase) &&
                            uri.AbsolutePath.Equals("/realms/publicaplus", StringComparison.OrdinalIgnoreCase))
                        {
                            return issuer;
                        }

                        throw new SecurityTokenInvalidIssuerException($"Issuer inválido: {issuer}");
                    }
                };
            });

        return services;
    }
}
