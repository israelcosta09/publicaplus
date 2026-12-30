using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct AcademicCoefficients(
    decimal Cr,
    decimal Ca,
    decimal Cp,
    int BctCredits,
    int BctTarget,
    int AeroCredits,
    int AeroTarget,
    int TotalCredits,
    int TotalTarget);
