using PublicaPlus.CourseCuration.Service.Domain.Courses;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;

public sealed record SyllabusExtractionResult(
    SyllabusSource Source,
    string Provider,
    IReadOnlyList<ExtractedConcept> Concepts);
