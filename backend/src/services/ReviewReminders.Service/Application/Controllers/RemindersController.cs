using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Application.Controllers;

[ApiController]
[Route("api/v1/reminders")]
public sealed class RemindersController(ReminderRepository repository) : ControllerBase
{
    public static StudentId? ResolveStudentId(ClaimsPrincipal user)
    {
        var subClaim = user.FindFirst("sub")?.Value;
        return StudentId.TryParse(subClaim, out var studentId) ? studentId : null;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Reminder>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<Reminder>>> ListAsync(
        [FromQuery] string? type,
        [FromQuery] bool? completed,
        CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(User);
        if (studentId is null)
        {
            return Unauthorized();
        }

        var reminders = await repository.ListByStudentAsync(studentId.Value, type, completed, cancellationToken);
        return Ok(reminders);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<Reminder>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Reminder>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(User);
        if (studentId is null)
        {
            return Unauthorized();
        }

        var reminder = await repository.GetByIdAsync(ReminderId.From(id), studentId.Value, cancellationToken);
        return reminder is null ? NotFound() : Ok(reminder);
    }

    [HttpPost]
    [ProducesResponseType<Reminder>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Reminder>> CreateAsync(
        [FromBody] Reminder reminder,
        CancellationToken cancellationToken)
    {
        reminder.Launch();
        await repository.AddAsync(reminder, cancellationToken);

        return CreatedAtAction(
            nameof(GetByIdAsync),
            new { id = reminder.Id.Value },
            reminder);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<Reminder>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Reminder>> UpdateAsync(
        Guid id,
        [FromBody] Reminder reminder,
        CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(User);
        if (studentId is null)
        {
            return Unauthorized();
        }

        var updated = await repository.UpdateAsync(reminder, studentId.Value, cancellationToken);
        if (!updated)
        {
            return NotFound();
        }

        var updatedReminder = await repository.GetByIdAsync(ReminderId.From(id), studentId.Value, cancellationToken);
        return Ok(updatedReminder);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var studentId = ResolveStudentId(User);
        if (studentId is null)
        {
            return Unauthorized();
        }

        var deleted = await repository.DeleteAsync(ReminderId.From(id), studentId.Value, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
