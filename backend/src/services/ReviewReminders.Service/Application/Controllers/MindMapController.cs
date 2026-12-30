using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.ReviewReminders.Service.Domain.MindMap;

namespace PublicaPlus.ReviewReminders.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/mindmap")]
public sealed class MindMapController(MindMapRepository repository) : ControllerBase
{
    [HttpGet("nodes")]
    [ProducesResponseType<IReadOnlyList<MindMapNode>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MindMapNode>>> ListNodesAsync(
        [FromQuery] string? courseCode,
        CancellationToken cancellationToken)
    {
        var nodes = await repository.ListAsync(courseCode, cancellationToken);
        return Ok(nodes);
    }

    [HttpPost("nodes")]
    [ProducesResponseType<MindMapNode>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MindMapNode>> CreateNodeAsync(
        [FromBody] MindMapNode node,
        CancellationToken cancellationToken)
    {
        node.Launch();
        await repository.AddAsync(node, cancellationToken);

        return Created($"/api/v1/mindmap/nodes/{node.Id.Value}", node);
    }

    [HttpPut("nodes/{id:guid}")]
    [ProducesResponseType<MindMapNode>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MindMapNode>> UpdateNodeAsync(
        Guid id,
        [FromBody] MindMapNode node,
        CancellationToken cancellationToken)
    {
        var nodeId = MindMapNodeId.From(id);
        node.Id = nodeId;

        if (node.ParentNodeId == nodeId)
        {
            return BadRequest("A mind map node cannot be its own parent.");
        }

        var result = await repository.UpdateAsync(node, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(nodeId, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("nodes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNodeAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(MindMapNodeId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
