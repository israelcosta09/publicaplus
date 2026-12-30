using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;

namespace PublicaPlus.StudyNotebook.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notebook/bookmarks")]
public sealed class VideoBookmarksController(VideoBookmarkRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VideoBookmark>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<VideoBookmark>>> ListAsync(
        [FromQuery] Guid? notebookPageId,
        [FromQuery] string? courseCode,
        [FromQuery] string? videoUrl,
        CancellationToken cancellationToken)
    {
        NotebookPageId? pageId = notebookPageId.HasValue && notebookPageId.Value != Guid.Empty
            ? NotebookPageId.From(notebookPageId.Value)
            : null;

        var bookmarks = await repository.ListAsync(pageId, courseCode, videoUrl, cancellationToken);
        return Ok(bookmarks);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<VideoBookmark>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VideoBookmark>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var bookmark = await repository.GetByIdAsync(VideoBookmarkId.From(id), cancellationToken);
        return bookmark is null ? NotFound() : Ok(bookmark);
    }

    [HttpPost]
    [ProducesResponseType<VideoBookmark>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<VideoBookmark>> CreateAsync(
        [FromBody] VideoBookmark bookmark,
        CancellationToken cancellationToken)
    {
        await repository.AddAsync(bookmark, cancellationToken);
        return Created($"/api/v1/notebook/bookmarks/{bookmark.Id.Value}", bookmark);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<VideoBookmark>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VideoBookmark>> UpdateAsync(
        Guid id,
        [FromBody] VideoBookmark bookmark,
        CancellationToken cancellationToken)
    {
        var result = await repository.UpdateAsync(bookmark, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updatedBookmark = await repository.GetByIdAsync(VideoBookmarkId.From(id), cancellationToken);
        return Ok(updatedBookmark);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(VideoBookmarkId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
