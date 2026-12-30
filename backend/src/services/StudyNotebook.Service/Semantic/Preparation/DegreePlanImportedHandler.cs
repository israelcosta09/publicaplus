using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;
using Wolverine;

namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed class DegreePlanImportedHandler(
    IMessageBus messageBus,
    CoursePreparationTracker tracker,
    StudyNotebookDbContext dbContext,
    StudentContext studentContext,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<DegreePlanImportedHandler> logger)
{
    public async Task Handle(DegreePlanCreated evt, CancellationToken cancellationToken)
    {
        studentContext.CurrentStudentId = StudentId.From(evt.StudentId);

        // Reset all previous student study progress when SIGAA transcript is re-imported
        tracker.ResetAll(evt.StudentId);
        await dbContext.NotebookPages.ExecuteDeleteAsync(cancellationToken);
        await dbContext.GuidedExercises.ExecuteDeleteAsync(cancellationToken);

        // Immediately mark all courses as PREPARING before AI concept extraction starts
        foreach (var course in evt.PlannedCourses)
        {
            tracker.TryStart(evt.StudentId, course.CourseCode, 10);
        }

        var aiBaseUrl = configuration["Services:AiOrchestration:BaseUrl"];

        foreach (var course in evt.PlannedCourses)
        {
            var concepts = await ExtractConceptsViaAiAsync(
                aiBaseUrl,
                course.CourseCode,
                course.CourseName,
                evt.AuthorizationHeader,
                cancellationToken);

            await messageBus.PublishAsync(new CoursePreparationRequested(
                evt.StudentId,
                course.CourseCode,
                concepts,
                evt.AuthorizationHeader));
        }
    }

    private async Task<IReadOnlyList<string>> ExtractConceptsViaAiAsync(
        string? aiBaseUrl,
        string courseCode,
        string courseName,
        string? authHeader,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(aiBaseUrl))
        {
            try
            {
                var client = httpClientFactory.CreateClient("AiOrchestration");
                var endpoint = $"{aiBaseUrl.TrimEnd('/')}/api/v1/ai/concepts/extractions";
                using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);

                req.Content = new StringContent(
                    JsonSerializer.Serialize(new
                    {
                        sourceText = $"Extraia os principais conceitos da ementa oficial da UFABC (GradMat / BC&T) para a disciplina {courseCode} - {courseName}.",
                        subjectHint = $"{courseCode} - {courseName}",
                        maxConcepts = 5
                    }),
                    Encoding.UTF8,
                    "application/json");

                using var res = await client.SendAsync(req, cancellationToken);
                if (res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("concepts", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        var ordered = new List<(int OrderIndex, string Title)>();
                        var fallbackIndex = 0;
                        foreach (var el in arr.EnumerateArray())
                        {
                            var t = el.TryGetProperty("title", out var tp) ? tp.GetString() : null;
                            if (!string.IsNullOrWhiteSpace(t))
                            {
                                var orderIdx = el.TryGetProperty("orderIndex", out var op) && op.TryGetInt32(out var parsedIdx)
                                    ? parsedIdx
                                    : fallbackIndex;
                                ordered.Add((orderIdx, t.Trim()));
                                fallbackIndex++;
                            }
                        }

                        if (ordered.Count > 0)
                        {
                            return ordered
                                .OrderBy(x => x.OrderIndex)
                                .Select(x => x.Title)
                                .ToList();
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "AI concept extraction failed for {CourseCode}; using fallback concepts.", courseCode);
            }
        }

        return
        [
            $"Fundamentos de {courseName}",
            $"Aplicações de {courseName}"
        ];
    }
}
