using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

namespace PublicaPlus.CurriculumCatalog.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/catalog/courses")]
public sealed class CatalogCoursesController(CatalogCourseRepository repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CatalogCourse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CatalogCourse>>> ListAsync(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] int? offeredInQuarter,
        CancellationToken cancellationToken)
    {
        var courses = await repository.ListAsync(search, category, offeredInQuarter, cancellationToken);
        return Ok(courses);
    }

    [HttpGet("{code}")]
    [ProducesResponseType<CatalogCourse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CatalogCourse>> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var course = await repository.GetByCodeAsync(CourseCode.From(code), cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }
}
