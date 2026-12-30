using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct DegreePlanSummary(
    DegreePlan Plan,
    AcademicCoefficients Coefficients);
