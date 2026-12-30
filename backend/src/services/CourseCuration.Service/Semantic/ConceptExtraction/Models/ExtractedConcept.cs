using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction.Models;

[ValueObject]
public readonly record struct ExtractedConcept(string Title, int OrderIndex);
