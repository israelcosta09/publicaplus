using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration;
using PublicaPlus.AiOrchestration.Service.Semantic.Orchestration.Models;

namespace PublicaPlus.AiOrchestration.Service.Application.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/ai")]
public sealed class AiOrchestrationController(AiOrchestrator orchestrator) : ControllerBase
{
    [HttpPost("feynman/evaluations")]
    public async Task<ActionResult<FeynmanInferenceResponse>> EvaluateFeynman(
        [FromBody] FeynmanInferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ConceptTitle) ||
            string.IsNullOrWhiteSpace(request.StudentExplanation))
        {
            return BadRequest("ConceptTitle and StudentExplanation are required.");
        }

        var response = await orchestrator.EvaluateFeynmanAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("ocr/diagnostics")]
    public async Task<ActionResult<OcrDiagnosticInferenceResponse>> DiagnoseOcr(
        [FromBody] OcrDiagnosticInferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ImageBase64))
        {
            return BadRequest("ImageBase64 is required.");
        }

        var response = await orchestrator.DiagnoseOcrAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("concepts/extractions")]
    public async Task<ActionResult<ConceptExtractionInferenceResponse>> ExtractConcepts(
        [FromBody] ConceptExtractionInferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SourceText) &&
            string.IsNullOrWhiteSpace(request.ImageBase64))
        {
            return BadRequest("SourceText or ImageBase64 is required.");
        }

        var response = await orchestrator.ExtractConceptsAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("videos/recommendations")]
    public async Task<ActionResult<VideoRecommendationInferenceResponse>> RecommendVideo(
        [FromBody] VideoRecommendationInferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            string.IsNullOrWhiteSpace(request.ConceptTitle))
        {
            return BadRequest("CourseCode and ConceptTitle are required.");
        }

        var response = await orchestrator.RecommendVideoAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("exercises/generations")]
    public async Task<ActionResult<ExerciseGenerationInferenceResponse>> GenerateExercises(
        [FromBody] ExerciseGenerationInferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            string.IsNullOrWhiteSpace(request.ConceptTitle))
        {
            return BadRequest("CourseCode and ConceptTitle are required.");
        }

        var response = await orchestrator.GenerateExercisesAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("socratic-tutor/turn")]
    public async Task<ActionResult<SocraticTutorTurnResponse>> RunSocraticTutorTurn(
        [FromBody] SocraticTutorTurnRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            string.IsNullOrWhiteSpace(request.ConceptTitle))
        {
            return BadRequest("CourseCode and ConceptTitle are required.");
        }

        var response = await orchestrator.RunSocraticTutorTurnAsync(request, cancellationToken);
        return Ok(response);
    }
}
