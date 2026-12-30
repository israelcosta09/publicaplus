using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace PublicaPlus.SharedKernel.Application.Identity;

public sealed class ServiceToServiceTokenProvider(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<ServiceToServiceTokenProvider> logger)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _cachedToken;
    private DateTimeOffset _expiresAtUtc = DateTimeOffset.MinValue;

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(_cachedToken) &&
            DateTimeOffset.UtcNow < _expiresAtUtc)
        {
            return _cachedToken;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_cachedToken) &&
                DateTimeOffset.UtcNow < _expiresAtUtc)
            {
                return _cachedToken;
            }

            var authority = (configuration["Authentication:Authority"]
                ?? "http://localhost:8080/realms/publicaplus").TrimEnd('/');
            var clientId = configuration["Authentication:ServiceClientId"]
                ?? "publicaplus-s2s";
            var clientSecret = configuration["Authentication:ServiceClientSecret"]
                ?? "publicaplus-s2s-secret";

            var tokenEndpoint = $"{authority}/protocol/openid-connect/token";
            var client = httpClientFactory.CreateClient("KeycloakTokenClient");
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret
            });

            using var response = await client.PostAsync(tokenEndpoint, form, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Keycloak client_credentials token request failed with HTTP {StatusCode}.",
                    (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("access_token", out var tokenProp))
            {
                return null;
            }

            var accessToken = tokenProp.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return null;
            }

            var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var expProp) &&
                            expProp.TryGetInt32(out var seconds)
                ? seconds
                : 300;

            _cachedToken = accessToken;
            _expiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(Math.Max(30, expiresIn - 60));
            return _cachedToken;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to acquire S2S access token from Keycloak.");
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }
}

public sealed class ServiceToServiceAuthHandler(
    ServiceToServiceTokenProvider tokenProvider) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Headers.Authorization is null)
        {
            var token = await tokenProvider.GetAccessTokenAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}

public static class ServiceToServiceAuthExtensions
{
    public static IServiceCollection AddPublicaPlusServiceToServiceAuth(
        this IServiceCollection services)
    {
        services.AddHttpClient("KeycloakTokenClient", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddSingleton<ServiceToServiceTokenProvider>();
        services.AddTransient<ServiceToServiceAuthHandler>();
        return services;
    }
}
