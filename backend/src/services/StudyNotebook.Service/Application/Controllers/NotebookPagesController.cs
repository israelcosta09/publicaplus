using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;

namespace PublicaPlus.StudyNotebook.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notebook/pages")]
public sealed class NotebookPagesController(NotebookPageRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<NotebookPage>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<NotebookPage>>> ListAsync(
        [FromQuery] string? courseCode,
        [FromQuery] string? concept,
        CancellationToken cancellationToken)
    {
        var pages = await repository.ListByCourseAsync(courseCode, concept, cancellationToken);
        return Ok(pages);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<NotebookPage>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotebookPage>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var page = await repository.GetByIdAsync(NotebookPageId.From(id), cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpPost]
    [ProducesResponseType<NotebookPage>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<NotebookPage>> CreateAsync(
        [FromBody] NotebookPage page,
        CancellationToken cancellationToken)
    {
        await repository.AddAsync(page, cancellationToken);
        return Created($"/api/v1/notebook/pages/{page.Id.Value}", page);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<NotebookPage>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotebookPage>> UpdateAsync(
        Guid id,
        [FromBody] NotebookPage page,
        CancellationToken cancellationToken)
    {
        var result = await repository.UpdateAsync(page, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updatedPage = await repository.GetByIdAsync(NotebookPageId.From(id), cancellationToken);
        return Ok(updatedPage);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(NotebookPageId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
