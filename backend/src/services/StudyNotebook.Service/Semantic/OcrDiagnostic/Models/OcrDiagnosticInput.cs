namespace PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;

public sealed record OcrDiagnosticInput(
    string CourseCode,
    string ConceptTitle,
    string Prompt,
    string ExpectedKeySteps,
    string? StudentAnswerText,
    string? OcrImageBase64);
