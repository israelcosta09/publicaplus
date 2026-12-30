using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.DegreePlanning.Service.Semantic.Documents;
using PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Events;
using PublicaPlus.SharedKernel.Domain.Identity;
using Wolverine;

namespace PublicaPlus.DegreePlanning.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/degree-plan")]
public sealed class DegreePlansController(
    DegreePlanRepository repository,
    PdfTextExtractor pdfTextExtractor,
    SigaaTranscriptParser transcriptParser,
    AcademicCoefficientsCalculator coefficientsCalculator,
    ChainReallocationService chainReallocationService,
    DocumentStorageClient documentStorageClient,
    StudentContext studentContext,
    IMessageBus messageBus) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DegreePlan>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DegreePlan>> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var plan = await repository.GetCurrentAsync(cancellationToken);
        return plan is null ? NotFound() : Ok(plan);
    }

    [HttpGet("summary")]
    [ProducesResponseType<DegreePlanSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DegreePlanSummary>> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var plan = await repository.GetCurrentAsync(cancellationToken);
        if (plan is null)
        {
            return NotFound();
        }

        var coefficients = coefficientsCalculator.Calculate(plan);
        return Ok(new DegreePlanSummary(plan, coefficients));
    }

    [HttpGet("coefficients")]
    [ProducesResponseType<AcademicCoefficients>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AcademicCoefficients>> GetCoefficientsAsync(CancellationToken cancellationToken)
    {
        var plan = await repository.GetCurrentAsync(cancellationToken);
        if (plan is null)
        {
            return NotFound();
        }

        return Ok(coefficientsCalculator.Calculate(plan));
    }

    [HttpPut("courses/{courseId:guid}/status")]
    [ProducesResponseType<DegreePlanSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DegreePlanSummary>> UpdateCourseStatusAsync(
        [FromRoute] Guid courseId,
        [FromBody] CourseStatusUpdate statusUpdate,
        CancellationToken cancellationToken)
    {
        var plan = await repository.GetCurrentForUpdateAsync(cancellationToken);
        if (plan is null)
        {
            return NotFound();
        }

        var targetCourseId = PlannedCourseId.From(courseId);
        var course = plan.Courses.FirstOrDefault(c => c.Id == targetCourseId);
        if (course is null)
        {
            return NotFound();
        }

        var previousStatus = course.Status;
        var previousGrade = course.Grade;

        course.UpdateStatus(statusUpdate.Status, statusUpdate.Grade);

        var historyEntry = chainReallocationService.ApplyIfNeeded(
            plan,
            course,
            previousStatus,
            previousGrade);

        await repository.UpdateAsync(plan, historyEntry, cancellationToken);

        var coefficients = coefficientsCalculator.Calculate(plan);
        return Ok(new DegreePlanSummary(plan, coefficients));
    }

    [HttpGet("history")]
    [ProducesResponseType<List<AdjustmentHistoryEntry>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AdjustmentHistoryEntry>>> ListHistoryAsync(CancellationToken cancellationToken)
    {
        var history = await repository.ListHistoryAsync(cancellationToken);
        return Ok(history);
    }

    [HttpPost("history/{historyId:guid}/reversions")]
    [ProducesResponseType<DegreePlanSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DegreePlanSummary>> RevertHistoryAsync(
        [FromRoute] Guid historyId,
        CancellationToken cancellationToken)
    {
        var plan = await repository.GetCurrentForUpdateAsync(cancellationToken);
        if (plan is null)
        {
            return NotFound();
        }

        var entry = await repository.GetHistoryEntryByIdAsync(
            AdjustmentHistoryId.From(historyId),
            cancellationToken);

        if (entry is null)
        {
            return NotFound();
        }

        var reversionEntry = chainReallocationService.Revert(plan, entry);
        await repository.UpdateAsync(plan, reversionEntry, cancellationToken);

        var coefficients = coefficientsCalculator.Calculate(plan);
        return Ok(new DegreePlanSummary(plan, coefficients));
    }

    [HttpPost]
    [ProducesResponseType<DegreePlan>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DegreePlan>> CreateOrReplaceAsync(
        [FromBody] DegreePlan plan,
        CancellationToken cancellationToken)
    {
        plan.CompleteOnboarding();
        await repository.ReplaceAsync(plan, cancellationToken);

        return Created("/api/v1/degree-plan", plan);
    }

    [HttpPost("sigaa-imports")]
    [ProducesResponseType<DegreePlan>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DegreePlan>> ImportSigaaAsync(
        [FromForm] IFormFile file,
        [FromForm] string interdisciplinaryDegree,
        [FromForm] string specificDegree,
        [FromForm] string currentQuarter,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("SIGAA transcript file is required.");
        }

        var studentId = studentContext.CurrentStudentId ?? StudentId.New();

        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);
        var pdfBytes = memoryStream.ToArray();

        Guid? uploadedDocumentId = null;

        try
        {
            await using (var uploadStream = new MemoryStream(pdfBytes, writable: false))
            {
                uploadedDocumentId = await documentStorageClient.UploadTemporaryAsync(
                    uploadStream,
                    file.FileName,
                    string.IsNullOrWhiteSpace(file.ContentType) ? "application/pdf" : file.ContentType,
                    "SIGAA_TRANSCRIPT",
                    ttlMinutes: 15,
                    cancellationToken: cancellationToken);
            }

            await using var extractStream = new MemoryStream(pdfBytes, writable: false);
            var extracted = await pdfTextExtractor.ExtractAsync(extractStream, cancellationToken);

            var plan = transcriptParser.ParseToDegreePlan(
                studentId,
                InterdisciplinaryDegree.From(interdisciplinaryDegree),
                specificDegree,
                AcademicQuarter.From(currentQuarter),
                extracted.Content);

            await repository.ReplaceAsync(plan, cancellationToken);

            // Publish DegreePlanImported event via Wolverine PostgreSQL queue (zero HTTP coupling)
            var plannedCourses = plan.Courses
                .Where(c => c.Quarter == plan.CurrentQuarter && c.Status == CourseStatus.Planned)
                .Select(c => new PlannedCourseRef(c.CourseCode.Value, c.CourseName))
                .ToList();

            if (plannedCourses.Count > 0)
            {
                var authHeader = Request.Headers.Authorization.FirstOrDefault();
                await messageBus.PublishAsync(new DegreePlanImported(
                    studentId.Value,
                    plan.CurrentQuarter.Value,
                    plannedCourses,
                    authHeader));
            }

            return Created("/api/v1/degree-plan", plan);
        }
        finally
        {
            if (uploadedDocumentId.HasValue)
            {
                await documentStorageClient.DisposeAsync(
                    uploadedDocumentId.Value,
                    cancellationToken: CancellationToken.None);
            }
        }
    }
}
