using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.ReviewReminders.Service.Domain.ExamReview;

namespace PublicaPlus.ReviewReminders.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/exam-review")]
public sealed class ExamReviewController(ExamReviewRepository repository) : ControllerBase
{
    [HttpGet("sessions")]
    [ProducesResponseType<IReadOnlyList<ExamReviewSession>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ExamReviewSession>>> ListSessionsAsync(
        [FromQuery] string? courseCode,
        CancellationToken cancellationToken)
    {
        var sessions = await repository.ListAsync(courseCode, cancellationToken);
        return Ok(sessions);
    }

    [HttpPost("sessions")]
    [ProducesResponseType<ExamReviewSession>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ExamReviewSession>> CreateSessionAsync(
        [FromBody] ExamReviewSession session,
        CancellationToken cancellationToken)
    {
        session.Launch();
        await repository.AddAsync(session, cancellationToken);

        return Created($"/api/v1/exam-review/sessions/{session.Id.Value}", session);
    }

    [HttpPut("sessions/{id:guid}/completion")]
    [ProducesResponseType<ExamReviewSession>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamReviewSession>> CompleteSessionAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var sessionId = ExamReviewSessionId.From(id);
        var result = await repository.CompleteAsync(sessionId, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(sessionId, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("sessions/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSessionAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(ExamReviewSessionId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
