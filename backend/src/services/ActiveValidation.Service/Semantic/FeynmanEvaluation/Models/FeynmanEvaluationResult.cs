using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation.Models;

[ValueObject]
public readonly record struct FeynmanEvaluationResult(
    int ClarityScore,
    string MasteryLevel,
    string FeedbackSummary,
    string GuidingQuestion);
