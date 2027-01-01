using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;
using PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;
using PublicaPlus.CourseCuration.Service.Semantic.Documents;
using System.Text;
using UglyToad.PdfPig;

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

    [HttpPost("concept-extractions")]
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

        var result = await extractor.ExtractFromRequestAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("pdf-extractions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    [ProducesResponseType<SyllabusExtractionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SyllabusExtractionResult>> ExtractConceptsFromPdfAsync(
        [FromForm] List<IFormFile>? files,
        IFormFile? file,
        [FromForm] string? courseName,
        CancellationToken cancellationToken)
    {
        var allFiles = new List<IFormFile>();
        if (files is { Count: > 0 }) allFiles.AddRange(files);
        if (file is not null && !allFiles.Contains(file)) allFiles.Add(file);

        if (allFiles.Count == 0 || allFiles.All(f => f.Length == 0))
        {
            return BadRequest("At least one non-empty PDF file is required.");
        }

        if (allFiles.Count == 1)
        {
            var single = allFiles[0];
            using var memoryStream = new MemoryStream();
            await single.CopyToAsync(memoryStream, cancellationToken);
            var pdfBytes = memoryStream.ToArray();

            await using (var uploadStream = new MemoryStream(pdfBytes, writable: false))
            {
                await documentStorageClient.UploadTemporaryAsync(
                    uploadStream,
                    single.FileName,
                    string.IsNullOrWhiteSpace(single.ContentType) ? "application/pdf" : single.ContentType,
                    "SYLLABUS",
                    ttlMinutes: null,
                    cancellationToken: cancellationToken);
            }

            var singleResult = await extractor.ExtractFromPdfBytesAsync(
                pdfBytes,
                courseName,
                cancellationToken);
            return Ok(singleResult);
        }

        var combined = new StringBuilder();
        foreach (var item in allFiles)
        {
            if (item.Length == 0) continue;
            using var ms = new MemoryStream();
            await item.CopyToAsync(ms, cancellationToken);
            ms.Position = 0;
            using var pdf = PdfDocument.Open(ms);
            combined.AppendLine($"=== {item.FileName} ===");
            foreach (var page in pdf.GetPages())
            {
                combined.AppendLine(page.Text);
            }
        }

        var result = await extractor.ExtractFromRequestAsync(
            new SyllabusExtractionRequest(
                CourseName: courseName,
                SyllabusText: combined.ToString(),
                FileName: string.Join(", ", allFiles.Select(f => f.FileName)),
                Base64Pdf: null),
            cancellationToken);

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
