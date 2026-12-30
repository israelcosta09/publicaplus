using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Semantic.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;

namespace PublicaPlus.StudyNotebook.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notebook/exercises")]
public sealed class GuidedExercisesController(
    GuidedExerciseRepository repository,
    OcrDiagnosticEvaluator evaluator,
    AiExerciseGenerator aiExerciseGenerator,
    StudentContext studentContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<GuidedExercise>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<GuidedExercise>>> ListAsync(
        [FromQuery] string? courseCode,
        [FromQuery] string? concept,
        CancellationToken cancellationToken)
    {
        var exercises = await repository.ListAsync(courseCode, concept, cancellationToken);
        return Ok(exercises);
    }

    [HttpPost("pdf-imports")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<IReadOnlyList<GuidedExercise>>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<GuidedExercise>>> ImportPdfListAsync(
        IFormFile file,
        [FromForm] string courseCode,
        [FromForm] string concept,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0 ||
            string.IsNullOrWhiteSpace(courseCode) ||
            string.IsNullOrWhiteSpace(concept))
        {
            return BadRequest("file, courseCode, and concept are required.");
        }

        using var reader = new StreamReader(file.OpenReadStream());
        var rawText = await reader.ReadToEndAsync(cancellationToken);
        var clippedText = rawText.Length > 15000 ? rawText[..15000] : rawText;

        var generatedItems = await aiExerciseGenerator.GenerateAsync(
            courseCode,
            concept,
            maxExercises: 20,
            cancellationToken,
            sourceText: clippedText);

        // Replace previously AI-generated exercises for this course + concept
        var existing = await repository.ListAsync(courseCode, concept, cancellationToken);
        foreach (var oldExercise in existing)
        {
            await repository.DeleteAsync(oldExercise.Id, cancellationToken);
        }

        var studentId = studentContext.CurrentStudentId ?? StudentId.New();
        var created = new List<GuidedExercise>();

        foreach (var item in generatedItems)
        {
            var exercise = new GuidedExercise(
                GuidedExerciseId.New(),
                studentId,
                courseCode,
                concept,
                item.Prompt,
                item.ExpectedKeySteps,
                null,
                null,
                null,
                "PENDING",
                DateTimeOffset.UtcNow);

            await repository.AddAsync(exercise, cancellationToken);
            created.Add(exercise);
        }

        return Created("/api/v1/notebook/exercises", created);
    }

    [HttpPost]
    [ProducesResponseType<GuidedExercise>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<GuidedExercise>> CreateAsync(
        [FromBody] GuidedExercise exercise,
        CancellationToken cancellationToken)
    {
        await repository.AddAsync(exercise, cancellationToken);
        return Created($"/api/v1/notebook/exercises/{exercise.Id.Value}", exercise);
    }

    [HttpPost("{id:guid}/diagnostics")]
    [ProducesResponseType<GuidedExercise>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GuidedExercise>> DiagnoseAsync(
        Guid id,
        [FromBody] OcrSubmission submission,
        CancellationToken cancellationToken)
    {
        var exerciseId = GuidedExerciseId.From(id);
        var existing = await repository.GetByIdAsync(exerciseId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var diagnostic = await evaluator.EvaluateAsync(
            new OcrDiagnosticInput(
                existing.CourseCode,
                existing.ConceptTitle,
                existing.Prompt,
                existing.ExpectedKeySteps,
                submission.StudentAnswerText,
                submission.OcrImageBase64),
            cancellationToken);

        var result = await repository.ApplyDiagnosticAsync(
            exerciseId,
            submission.StudentAnswerText,
            submission.OcrImageBase64,
            diagnostic.FormattedFeedback,
            diagnostic.MasteryStatus,
            cancellationToken);

        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(exerciseId, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(GuidedExerciseId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
