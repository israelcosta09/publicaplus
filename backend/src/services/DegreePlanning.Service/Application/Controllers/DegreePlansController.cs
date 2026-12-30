using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/degree-plan")]
public sealed class DegreePlansController(
    DegreePlanRepository repository,
    PdfTextExtractor pdfTextExtractor,
    SigaaTranscriptParser transcriptParser,
    StudentContext studentContext) : ControllerBase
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

    [HttpPost("import-sigaa")]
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

        await using var stream = file.OpenReadStream();
        var extracted = await pdfTextExtractor.ExtractAsync(stream, cancellationToken);

        var plan = transcriptParser.ParseToDegreePlan(
            studentId,
            InterdisciplinaryDegree.From(interdisciplinaryDegree),
            specificDegree,
            AcademicQuarter.From(currentQuarter),
            extracted.Content);

        await repository.ReplaceAsync(plan, cancellationToken);

        return Created("/api/v1/degree-plan", plan);
    }
}
