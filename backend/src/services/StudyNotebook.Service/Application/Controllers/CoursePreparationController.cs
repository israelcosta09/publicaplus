using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Semantic.Preparation;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;
using System.Text;
using UglyToad.PdfPig;
using Wolverine;

namespace PublicaPlus.StudyNotebook.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notebook/preparations")]
public sealed class CoursePreparationController(
    IMessageBus messageBus,
    CoursePreparationTracker tracker,
    StudyNotebookDbContext dbContext,
    StudentContext studentContext) : ControllerBase
{
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<CoursePreparationStatus>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoursePreparationStatus>> StartPreparationAsync(
        [FromBody] CoursePreparationRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            request.Concepts is null ||
            request.Concepts.Count == 0)
        {
            return BadRequest("CourseCode and at least one concept are required.");
        }

        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var normalizedCode = request.CourseCode.Trim().ToUpperInvariant();
        var cleanConcepts = request.Concepts
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (request.ReplaceExisting)
        {
            tracker.ResetCourse(studentId, normalizedCode);
            await dbContext.NotebookPages
                .Where(p => p.CourseCode == normalizedCode)
                .ExecuteDeleteAsync(cancellationToken);
            await dbContext.GuidedExercises
                .Where(e => e.CourseCode == normalizedCode)
                .ExecuteDeleteAsync(cancellationToken);
        }

        var totalTasks = cleanConcepts.Count * 2;
        if (tracker.TryStart(studentId, normalizedCode, totalTasks))
        {
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            await messageBus.PublishAsync(new CoursePreparationRequested(
                studentId,
                normalizedCode,
                cleanConcepts,
                authHeader,
                request.SourceText));
        }

        var status = tracker.Get(studentId, normalizedCode);
        return Accepted(status);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType<CoursePreparationStatus>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoursePreparationStatus>> StartPreparationFromFilesAsync(
        [FromForm] string courseCode,
        [FromForm] List<string> concepts,
        [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(courseCode) || concepts is null || concepts.Count == 0)
        {
            return BadRequest("CourseCode and at least one concept are required.");
        }

        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var cleanConcepts = concepts
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sb = new StringBuilder();
        foreach (var file in files ?? [])
        {
            if (file.Length == 0) continue;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext == ".pdf")
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms, cancellationToken);
                ms.Position = 0;
                using var pdf = PdfDocument.Open(ms);
                sb.AppendLine($"=== {file.FileName} ===");
                foreach (var page in pdf.GetPages())
                {
                    sb.AppendLine(page.Text);
                }
            }
            else if (ext == ".txt")
            {
                using var reader = new StreamReader(file.OpenReadStream());
                sb.AppendLine($"=== {file.FileName} ===");
                sb.AppendLine(await reader.ReadToEndAsync(cancellationToken));
            }
        }

        var extractedText = sb.ToString().Trim();

        tracker.ResetCourse(studentId, normalizedCode);
        await dbContext.NotebookPages
            .Where(p => p.CourseCode == normalizedCode)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.GuidedExercises
            .Where(e => e.CourseCode == normalizedCode)
            .ExecuteDeleteAsync(cancellationToken);

        var totalTasks = cleanConcepts.Count * 2;
        if (tracker.TryStart(studentId, normalizedCode, totalTasks))
        {
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            await messageBus.PublishAsync(new CoursePreparationRequested(
                studentId,
                normalizedCode,
                cleanConcepts,
                authHeader,
                string.IsNullOrWhiteSpace(extractedText) ? null : extractedText));
        }

        var status = tracker.Get(studentId, normalizedCode);
        return Accepted(status);
    }

    [HttpPost("batch")]
    [ProducesResponseType<IReadOnlyList<CoursePreparationStatus>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CoursePreparationStatus>>> StartBatchPreparationAsync(
        [FromBody] DegreePlanPreparationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Courses is null || request.Courses.Count == 0)
        {
            return BadRequest("At least one course is required.");
        }

        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        var statuses = new List<CoursePreparationStatus>();

        foreach (var course in request.Courses)
        {
            if (string.IsNullOrWhiteSpace(course.CourseCode)) continue;

            var cleanConcepts = (course.Concepts ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (cleanConcepts.Count == 0)
            {
                cleanConcepts.Add($"Fundamentos de {course.CourseCode.Trim()}");
            }

            if (tracker.TryStart(studentId, course.CourseCode, cleanConcepts.Count * 2))
            {
                await messageBus.PublishAsync(new CoursePreparationRequested(
                    studentId,
                    course.CourseCode.Trim().ToUpperInvariant(),
                    cleanConcepts,
                    authHeader));
            }

            statuses.Add(tracker.Get(studentId, course.CourseCode));
        }

        return Accepted(statuses);
    }

    [HttpGet("{courseCode}")]
    [ProducesResponseType<CoursePreparationStatus>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoursePreparationStatus>> GetStatusAsync(
        string courseCode,
        CancellationToken cancellationToken)
    {
        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var normalizedCode = courseCode.Trim().ToUpperInvariant();
        var hasExistingContent = await dbContext.NotebookPages
            .AsNoTracking()
            .AnyAsync(p => p.CourseCode == normalizedCode, cancellationToken);
        return Ok(tracker.Get(studentId, normalizedCode, hasExistingContent));
    }

    [HttpGet("{courseCode}/stream")]
    public async Task StreamStatusAsync(string courseCode, CancellationToken cancellationToken)
    {
        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var normalizedCode = courseCode.Trim().ToUpperInvariant();

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Connection = "keep-alive";

        var jsonOptions = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        };

        var (subId, reader) = tracker.Subscribe(studentId, normalizedCode);
        try
        {
            var hasExistingContent = await dbContext.NotebookPages
                .AsNoTracking()
                .AnyAsync(p => p.CourseCode == normalizedCode, cancellationToken);
            var initial = tracker.Get(studentId, normalizedCode, hasExistingContent);
            await Response.WriteAsync($"data: {System.Text.Json.JsonSerializer.Serialize(initial, jsonOptions)}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            if (initial.Status is "READY" or "FAILED")
            {
                return;
            }

            await foreach (var update in reader.ReadAllAsync(cancellationToken))
            {
                await Response.WriteAsync($"data: {System.Text.Json.JsonSerializer.Serialize(update, jsonOptions)}\n\n", cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);

                if (update.Status is "READY" or "FAILED")
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected
        }
        finally
        {
            tracker.Unsubscribe(studentId, normalizedCode, subId);
        }
    }
}
