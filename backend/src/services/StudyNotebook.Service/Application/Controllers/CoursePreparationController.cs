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
    [ProducesResponseType<CoursePreparationStatus>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoursePreparationStatus>> StartPreparationAsync(
        [FromBody] CoursePreparationRequest request,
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
            await messageBus.PublishAsync(new CoursePreparationRequested(
                studentId,
                request.CourseCode.Trim().ToUpperInvariant(),
                cleanConcepts,
                authHeader));
        }

        var status = tracker.Get(studentId, request.CourseCode);
        return Accepted(status);
    }

    [HttpPost("batch")]
    [ProducesResponseType<IReadOnlyList<CoursePreparationStatus>>(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CoursePreparationStatus>>> StartBatchPreparationAsync(
        [FromBody] DegreePlanPreparationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Courses is null || request.Courses.Count == 0)
        {
            return BadRequest("At least one course is required.");
        }

        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        var statuses = new List<CoursePreparationStatus>();

        foreach (var course in request.Courses)
        {
            if (string.IsNullOrWhiteSpace(course.CourseCode)) continue;

            var cleanConcepts = (course.Concepts ?? [])
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (cleanConcepts.Count == 0)
            {
                cleanConcepts.Add($"Fundamentos de {course.CourseCode.Trim()}");
            }

            if (tracker.TryStart(studentId, course.CourseCode, cleanConcepts.Count * 2))
            {
                await messageBus.PublishAsync(new CoursePreparationRequested(
                    studentId,
                    course.CourseCode.Trim().ToUpperInvariant(),
                    cleanConcepts,
                    authHeader));
            }

            statuses.Add(tracker.Get(studentId, course.CourseCode));
        }

        return Accepted(statuses);
    }

    [HttpGet("{courseCode}")]
    [ProducesResponseType<CoursePreparationStatus>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<CoursePreparationStatus> GetStatus(string courseCode)
    {
        var studentId = (studentContext.CurrentStudentId ?? StudentId.New()).Value;
        return Ok(tracker.Get(studentId, courseCode));
    }
}
