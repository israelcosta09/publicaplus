using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Semantic.Storage;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DocumentManagement.Service.Application.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/documents")]
public sealed class DocumentsController(
    StoredDocumentRepository repository,
    BlobStorage blobStorage,
    StudentContext studentContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StoredDocument>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<StoredDocument>>> ListAsync(
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        DocumentCategory? parsedCategory = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!DocumentCategory.TryParse(category, out var validCategory))
            {
                return BadRequest($"Invalid document category '{category}'.");
            }

            parsedCategory = validCategory;
        }

        var documents = await repository.ListAsync(parsedCategory, cancellationToken);
        return Ok(documents);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<StoredDocument>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StoredDocument>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(DocumentId.From(id), cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(DocumentId.From(id), cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        var stream = await blobStorage.ReadAsync(document.StorageKey, cancellationToken);
        if (stream is null)
        {
            return NotFound();
        }

        return File(stream, document.ContentType, document.FileName);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<StoredDocument>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<StoredDocument>> UploadAsync(
        IFormFile? file,
        [FromForm] string? category,
        [FromForm] int? ttlMinutes,
        CancellationToken cancellationToken)
    {
        if (studentContext.CurrentStudentId is null)
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest("A non-empty file is required.");
        }

        if (!DocumentCategory.TryParse(category, out var parsedCategory))
        {
            return BadRequest($"Invalid document category '{category}'. Expected SIGAA_TRANSCRIPT, SYLLABUS, EXERCISE_LIST, or CANVAS_SNAPSHOT.");
        }

        if (ttlMinutes.HasValue && ttlMinutes.Value <= 0)
        {
            return BadRequest("ttlMinutes must be greater than zero.");
        }

        var studentId = studentContext.CurrentStudentId.Value;
        var documentId = DocumentId.New();
        var safeFileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(safeFileName))
        {
            safeFileName = $"{documentId.Value}.bin";
        }

        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;

        var storageKey = $"{studentId.Value:D}/{documentId.Value:D}/{safeFileName}";
        var now = DateTimeOffset.UtcNow;
        DateTimeOffset? expiresAt = ttlMinutes.HasValue ? now.AddMinutes(ttlMinutes.Value) : null;

        await using (var uploadStream = file.OpenReadStream())
        {
            await blobStorage.SaveAsync(storageKey, uploadStream, cancellationToken);
        }

        var document = new StoredDocument(
            documentId,
            studentId,
            parsedCategory,
            safeFileName,
            contentType,
            file.Length,
            storageKey,
            expiresAt,
            disposedAt: null,
            createdAt: now);

        await repository.AddAsync(document, cancellationToken);

        return Created($"/api/v1/documents/{document.Id.Value}", document);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var documentId = DocumentId.From(id);
        var existing = await repository.GetByIdAsync(documentId, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        await blobStorage.DeleteAsync(existing.StorageKey, cancellationToken);

        var result = await repository.MarkDisposedAsync(documentId, cancellationToken);
        return result.IsFailure ? NotFound() : NoContent();
    }
}
