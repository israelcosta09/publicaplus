using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;

[ValueObject]
public readonly record struct SyllabusExtractionRequest(
    string? CourseName,
    string? SyllabusText,
    string? FileName,
    string? Base64Pdf);
