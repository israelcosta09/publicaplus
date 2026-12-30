using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation;

namespace PublicaPlus.ActiveValidation.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/feynman/sessions")]
public sealed class FeynmanSessionsController(
    FeynmanSessionRepository repository,
    FeynmanEvaluator evaluator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FeynmanSession>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<FeynmanSession>>> ListAsync(
        [FromQuery] string? courseCode,
        [FromQuery] string? concept,
        CancellationToken cancellationToken)
    {
        var sessions = await repository.ListAsync(courseCode, concept, cancellationToken);
        return Ok(sessions);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<FeynmanSession>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeynmanSession>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var session = await repository.GetByIdAsync(FeynmanSessionId.From(id), cancellationToken);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpPost]
    [ProducesResponseType<FeynmanSession>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<FeynmanSession>> CreateAsync(
        [FromBody] FeynmanSession session,
        CancellationToken cancellationToken)
    {
        await repository.AddAsync(session, cancellationToken);
        return Created($"/api/v1/feynman/sessions/{session.Id.Value}", session);
    }

    [HttpPost("{id:guid}/evaluate")]
    [ProducesResponseType<FeynmanSession>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeynmanSession>> EvaluateAsync(
        Guid id,
        [FromBody] FeynmanEvaluationSubmission submission,
        CancellationToken cancellationToken)
    {
        var sessionId = FeynmanSessionId.From(id);
        var existing = await repository.GetByIdAsync(sessionId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var authorizationHeader = Request.Headers.Authorization.FirstOrDefault();
        var evaluation = await evaluator.EvaluateAsync(
            existing.ConceptTitle,
            submission.StudentExplanation,
            authorizationHeader,
            cancellationToken);

        var updateResult = await repository.UpdateEvaluationAsync(
            sessionId,
            submission.StudentExplanation,
            evaluation.ClarityScore,
            MasteryLevel.From(evaluation.MasteryLevel),
            evaluation.FeedbackSummary,
            evaluation.GuidingQuestion,
            cancellationToken);

        if (updateResult.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(sessionId, cancellationToken);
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
        var result = await repository.DeleteAsync(FeynmanSessionId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
