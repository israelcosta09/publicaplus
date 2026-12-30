using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;

[ValueObject]
public readonly record struct OcrSubmission(
    string? StudentAnswerText,
    string? OcrImageBase64);
