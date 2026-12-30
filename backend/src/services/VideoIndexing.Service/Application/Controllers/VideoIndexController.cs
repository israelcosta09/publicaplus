using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;

namespace PublicaPlus.VideoIndexing.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/videos/index")]
public sealed class VideoIndexController(IndexedVideoRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<IndexedVideo>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<IndexedVideo>>> ListAsync(
        [FromQuery] string? courseCode,
        [FromQuery] string? concept,
        CancellationToken cancellationToken)
    {
        var videos = await repository.ListAsync(courseCode, concept, cancellationToken);
        return Ok(videos);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<IndexedVideo>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndexedVideo>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var video = await repository.GetByIdAsync(VideoIndexId.From(id), cancellationToken);
        return video is null ? NotFound() : Ok(video);
    }

    [HttpPost]
    [ProducesResponseType<IndexedVideo>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IndexedVideo>> CreateAsync(
        [FromBody] IndexedVideo video,
        CancellationToken cancellationToken)
    {
        await repository.AddAsync(video, cancellationToken);
        return Created($"/api/v1/videos/index/{video.Id.Value}", video);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<IndexedVideo>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndexedVideo>> UpdateAsync(
        Guid id,
        [FromBody] IndexedVideo video,
        CancellationToken cancellationToken)
    {
        var videoId = VideoIndexId.From(id);
        var result = await repository.UpdateAsync(videoId, video, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(videoId, cancellationToken);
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
        var result = await repository.DeleteAsync(VideoIndexId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
