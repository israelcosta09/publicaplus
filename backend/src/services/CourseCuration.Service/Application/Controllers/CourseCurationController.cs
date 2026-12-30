using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;
using PublicaPlus.CourseCuration.Service.Semantic.Documents;

namespace PublicaPlus.CourseCuration.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/course-curation")]
public sealed class CourseCurationController(
    CuratedCourseRepository repository,
    SyllabusConceptExtractor extractor,
    DocumentStorageClient documentStorageClient) : ControllerBase
{
    [HttpGet("courses")]
    [ProducesResponseType<IReadOnlyList<CuratedCourse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CuratedCourse>>> ListCoursesAsync(
        CancellationToken cancellationToken)
    {
        var courses = await repository.ListAsync(cancellationToken);
        return Ok(courses);
    }

    [HttpGet("courses/{id:guid}")]
    [ProducesResponseType<CuratedCourse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuratedCourse>> GetCourseByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var course = await repository.GetByIdAsync(CuratedCourseId.From(id), cancellationToken);
        return course is null ? NotFound() : Ok(course);
    }

    [HttpPost("courses")]
    [ProducesResponseType<CuratedCourse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CuratedCourse>> CreateCourseAsync(
        [FromBody] CuratedCourse course,
        CancellationToken cancellationToken)
    {
        course.Launch();
        await repository.AddAsync(course, cancellationToken);

        return Created($"/api/v1/course-curation/courses/{course.Id.Value}", course);
    }

    [HttpPut("courses/{id:guid}")]
    [ProducesResponseType<CuratedCourse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuratedCourse>> UpdateCourseAsync(
        Guid id,
        [FromBody] CuratedCourse course,
        CancellationToken cancellationToken)
    {
        course.Id = CuratedCourseId.From(id);
        var result = await repository.UpdateAsync(course, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetByIdAsync(CuratedCourseId.From(id), cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("courses/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCourseAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await repository.DeleteAsync(CuratedCourseId.From(id), cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }

    [HttpPost("extract")]
    [ProducesResponseType<SyllabusExtractionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SyllabusExtractionResult>> ExtractConceptsAsync(
        [FromBody] SyllabusExtractionRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.SyllabusText) &&
            string.IsNullOrWhiteSpace(request.Base64Pdf) &&
            string.IsNullOrWhiteSpace(request.CourseName))
        {
            return BadRequest("Provide syllabusText, base64Pdf, or courseName for extraction.");
        }

        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        var result = await extractor.ExtractFromRequestAsync(request, cancellationToken, authHeader);
        return Ok(result);
    }

    [HttpPost("extract-pdf")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<SyllabusExtractionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SyllabusExtractionResult>> ExtractConceptsFromPdfAsync(
        IFormFile file,
        [FromForm] string? courseName,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty PDF file is required.");
        }

        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);
        var pdfBytes = memoryStream.ToArray();

        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        await using (var uploadStream = new MemoryStream(pdfBytes, writable: false))
        {
            await documentStorageClient.UploadTemporaryAsync(
                uploadStream,
                file.FileName,
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/pdf" : file.ContentType,
                "SYLLABUS",
                ttlMinutes: null,
                authHeader,
                cancellationToken);
        }

        var result = await extractor.ExtractFromPdfBytesAsync(
            pdfBytes,
            courseName,
            cancellationToken,
            authHeader);

        return Ok(result);
    }

    [HttpGet("courses/{courseId:guid}/concepts")]
    [ProducesResponseType<IReadOnlyList<CourseConcept>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CourseConcept>>> ListConceptsAsync(
        Guid courseId,
        CancellationToken cancellationToken)
    {
        var concepts = await repository.ListConceptsAsync(CuratedCourseId.From(courseId), cancellationToken);
        return Ok(concepts);
    }

    [HttpPost("courses/{courseId:guid}/concepts")]
    [ProducesResponseType<CourseConcept>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseConcept>> AddConceptAsync(
        Guid courseId,
        [FromBody] CourseConcept concept,
        CancellationToken cancellationToken)
    {
        var typedCourseId = CuratedCourseId.From(courseId);
        concept.AttachToCourse(typedCourseId, concept.StudentId, concept.OrderIndex);

        var result = await repository.AddConceptAsync(typedCourseId, concept, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        return Created(
            $"/api/v1/course-curation/courses/{courseId}/concepts/{concept.Id.Value}",
            concept);
    }

    [HttpPut("courses/{courseId:guid}/concepts/{conceptId:guid}")]
    [ProducesResponseType<CourseConcept>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseConcept>> UpdateConceptAsync(
        Guid courseId,
        Guid conceptId,
        [FromBody] CourseConcept concept,
        CancellationToken cancellationToken)
    {
        var typedCourseId = CuratedCourseId.From(courseId);
        var typedConceptId = CourseConceptId.From(conceptId);
        concept.Id = typedConceptId;
        concept.CuratedCourseId = typedCourseId;

        var result = await repository.UpdateConceptAsync(typedCourseId, concept, cancellationToken);
        if (result.IsFailure)
        {
            return NotFound();
        }

        var updated = await repository.GetConceptByIdAsync(typedCourseId, typedConceptId, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("courses/{courseId:guid}/concepts/{conceptId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteConceptAsync(
        Guid courseId,
        Guid conceptId,
        CancellationToken cancellationToken)
    {
        var result = await repository.DeleteConceptAsync(
            CuratedCourseId.From(courseId),
            CourseConceptId.From(conceptId),
            cancellationToken);

        return result.IsFailure ? NotFound() : NoContent();
    }
}
