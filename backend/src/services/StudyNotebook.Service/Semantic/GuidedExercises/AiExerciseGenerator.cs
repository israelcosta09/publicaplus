using System.Text;
using System.Text.Json;

namespace PublicaPlus.StudyNotebook.Service.Semantic.GuidedExercises;

public sealed record GeneratedGuidedExerciseItem(
    string Prompt,
    string ExpectedKeySteps);

public sealed class AiExerciseGenerator(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<AiExerciseGenerator> logger,
    IHttpContextAccessor? httpContextAccessor = null)
{
    public async Task<IReadOnlyList<GeneratedGuidedExerciseItem>> GenerateAsync(
        string courseCode,
        string conceptTitle,
        int maxExercises = 6,
        CancellationToken cancellationToken = default,
        string? sourceText = null)
    {
        var baseUrl = configuration["Services:AiOrchestration:BaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            try
            {
                var client = httpClientFactory.CreateClient("AiOrchestration");
                var endpoint = $"{baseUrl.TrimEnd('/')}/api/v1/ai/exercises/generations";
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);

                var authHeader = httpContextAccessor?.HttpContext?.Request.Headers.Authorization.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(authHeader))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", authHeader);
                }

                request.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        courseCode,
                        conceptTitle,
                        maxExercises,
                        sourceText
                    }),
                    Encoding.UTF8,
                    "application/json");

                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("exercises", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        var items = new List<GeneratedGuidedExerciseItem>();
                        foreach (var el in arr.EnumerateArray())
                        {
                            var prompt = el.TryGetProperty("prompt", out var p) ? p.GetString() : null;
                            var steps = el.TryGetProperty("expectedKeySteps", out var k) ? k.GetString() : null;
                            if (!string.IsNullOrWhiteSpace(prompt))
                            {
                                items.Add(new GeneratedGuidedExerciseItem(
                                    prompt.Trim(),
                                    string.IsNullOrWhiteSpace(steps)
                                        ? "Apresentar desenvolvimento completo e resposta final."
                                        : steps.Trim()));
                            }
                        }

                        if (items.Count > 0)
                        {
                            return items;
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AiOrchestration exercise generation failed; using local fallback.");
            }
        }

        var normalizedCourse = courseCode.Trim().ToUpperInvariant();
        var normalizedConcept = conceptTitle.Trim();
        return
        [
            new GeneratedGuidedExerciseItem(
                $"[{normalizedCourse}] Defina formalmente {normalizedConcept} e resolva um exemplo aplicado.",
                $"1. Enunciar a definição de {normalizedConcept}.\n2. Aplicar ao exemplo passo a passo."),
            new GeneratedGuidedExerciseItem(
                $"[{normalizedCourse}] Resolva um exercício típico de prova da UFABC sobre {normalizedConcept}.",
                $"1. Modelar o problema.\n2. Executar os cálculos intermediários.\n3. Validar o resultado final.")
        ];
    }
}
