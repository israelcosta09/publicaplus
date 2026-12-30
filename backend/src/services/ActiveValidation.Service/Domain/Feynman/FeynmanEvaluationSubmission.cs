using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PublicaPlus.ActiveValidation.Service.Domain.Feynman;

public readonly record struct FeynmanEvaluationSubmission
{
    [Required(ErrorMessage = "Student explanation is required.")]
    [StringLength(8000, MinimumLength = 10, ErrorMessage = "Student explanation must be between 10 and 8000 characters.")]
    public string StudentExplanation { get; }

    public bool WithConsultation { get; }

    [JsonConstructor]
    public FeynmanEvaluationSubmission(string studentExplanation, bool withConsultation = false)
    {
        if (string.IsNullOrWhiteSpace(studentExplanation))
        {
            throw new ArgumentException("Student explanation is required.", nameof(studentExplanation));
        }

        var trimmed = studentExplanation.Trim();
        if (trimmed.Length < 10)
        {
            throw new ArgumentException("Student explanation must be at least 10 characters long.", nameof(studentExplanation));
        }

        StudentExplanation = trimmed;
        WithConsultation = withConsultation;
    }
}
