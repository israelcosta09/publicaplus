using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Semantic;

namespace PublicaPlus.VideoIndexing.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/videos/index")]
public sealed class VideoIndexController(
    IndexedVideoRepository repository,
    AiVideoRecommender aiVideoRecommender,
    StudentContext studentContext) : ControllerBase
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

    [HttpPost("auto-index")]
    [ProducesResponseType<IndexedVideo>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IndexedVideo>> AutoIndexAsync(
        [FromQuery] string courseCode,
        [FromQuery] string concept,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(courseCode) || string.IsNullOrWhiteSpace(concept))
        {
            return BadRequest("courseCode and concept are required.");
        }

        var existing = await repository.ListAsync(courseCode, concept, cancellationToken);
        if (existing.Count > 0)
        {
            return Ok(existing[0]);
        }

        var recommendation = await aiVideoRecommender.RecommendAsync(
            courseCode,
            concept,
            cancellationToken);

        var studentId = studentContext.CurrentStudentId ?? StudentId.New();
        var generated = new IndexedVideo(
            VideoIndexId.New(),
            studentId,
            courseCode,
            concept,
            recommendation.VideoUrl,
            recommendation.Title,
            recommendation.StartSeconds,
            recommendation.Note,
            DateTimeOffset.UtcNow);

        await repository.AddAsync(generated, cancellationToken);
        return Created($"/api/v1/videos/index/{generated.Id.Value}", generated);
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
