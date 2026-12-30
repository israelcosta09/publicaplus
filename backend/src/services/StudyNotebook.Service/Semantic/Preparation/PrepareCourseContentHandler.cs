using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Semantic.GuidedExercises;

namespace PublicaPlus.StudyNotebook.Service.Semantic.Preparation;

public sealed class PrepareCourseContentHandler(
    GuidedExerciseRepository exerciseRepository,
    AiExerciseGenerator aiExerciseGenerator,
    CoursePreparationTracker tracker,
    StudentContext studentContext,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<PrepareCourseContentHandler> logger)
{
    public async Task Handle(CoursePreparationRequested command, CancellationToken cancellationToken)
    {
        studentContext.CurrentStudentId = StudentId.From(command.StudentId);

        var orderedSteps = command.Concepts
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .SelectMany(c => new[]
            {
                $"Gerar lista guiada: {c}",
                $"Indexar videoaula: {c}"
            })
            .ToList();

        tracker.SetSteps(command.StudentId, command.CourseCode, orderedSteps);

        try
        {
            var videoBaseUrl = configuration["Services:VideoIndexing:BaseUrl"];

            foreach (var concept in command.Concepts)
            {
                if (string.IsNullOrWhiteSpace(concept))
                {
                    continue;
                }

                // 1. Generate guided exercises if none exist yet
                var existing = await exerciseRepository.ListAsync(command.CourseCode, concept, cancellationToken);
                if (existing.Count == 0)
                {
                    var generatedItems = await aiExerciseGenerator.GenerateAsync(
                        command.CourseCode,
                        concept,
                        maxExercises: 6,
                        cancellationToken: cancellationToken,
                        authorizationHeader: command.AuthorizationHeader);

                    foreach (var item in generatedItems)
                    {
                        var exercise = new GuidedExercise(
                            GuidedExerciseId.New(),
                            StudentId.From(command.StudentId),
                            command.CourseCode,
                            concept,
                            item.Prompt,
                            item.ExpectedKeySteps,
                            null,
                            null,
                            null,
                            "PENDING",
                            DateTimeOffset.UtcNow);

                        await exerciseRepository.AddAsync(exercise, cancellationToken);
                    }
                }

                tracker.Advance(command.StudentId, command.CourseCode, $"Lista guiada pronta: {concept}");

                // 2. Trigger video auto-indexing in VideoIndexing.Service
                if (!string.IsNullOrWhiteSpace(videoBaseUrl))
                {
                    try
                    {
                        var client = httpClientFactory.CreateClient("AiOrchestration");
                        var url = $"{videoBaseUrl.TrimEnd('/')}/api/v1/videos/index/auto-index?courseCode={Uri.EscapeDataString(command.CourseCode)}&concept={Uri.EscapeDataString(concept)}";
                        using var req = new HttpRequestMessage(HttpMethod.Post, url);
                        if (!string.IsNullOrWhiteSpace(command.AuthorizationHeader))
                        {
                            req.Headers.TryAddWithoutValidation("Authorization", command.AuthorizationHeader);
                        }
                        using var res = await client.SendAsync(req, cancellationToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning(ex, "Async video auto-index failed for {Course} / {Concept}.", command.CourseCode, concept);
                    }
                }

                tracker.Advance(command.StudentId, command.CourseCode, $"Videoaula indexada: {concept}");
            }

            tracker.Complete(command.StudentId, command.CourseCode);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Course preparation failed for {Course}.", command.CourseCode);
            tracker.Fail(command.StudentId, command.CourseCode, "Falha parcial na preparação com IA.");
        }
    }
}
