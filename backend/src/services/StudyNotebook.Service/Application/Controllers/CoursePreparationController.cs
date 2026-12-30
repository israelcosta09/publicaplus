using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Semantic.Preparation;
using Wolverine;

namespace PublicaPlus.StudyNotebook.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notebook/preparations")]
public sealed class CoursePreparationController(
    IMessageBus messageBus,
    CoursePreparationTracker tracker,
    StudentContext studentContext) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CoursePreparationStatusDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoursePreparationStatusDto>> StartPreparationAsync(
        [FromBody] StartCoursePreparationRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CourseCode) ||
            request.Concepts is null ||
            request.Concepts.Count == 0)
        {
            return BadRequest("CourseCode and at least one concept are required.");
        }

        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var cleanConcepts = request.Concepts
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var totalTasks = cleanConcepts.Count * 2;
        if (tracker.TryStart(studentId, request.CourseCode, totalTasks))
        {
            var authHeader = Request.Headers.Authorization.FirstOrDefault();
            await messageBus.PublishAsync(new PrepareCourseContentCommand(
                studentId,
                request.CourseCode.Trim().ToUpperInvariant(),
                cleanConcepts,
                authHeader));
        }

        var status = tracker.Get(studentId, request.CourseCode);
        return Accepted(status);
    }

    [HttpGet("{courseCode}")]
    [ProducesResponseType<CoursePreparationStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<CoursePreparationStatusDto> GetStatus(string courseCode)
    {
        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        return Ok(tracker.Get(studentId, courseCode));
    }
}
