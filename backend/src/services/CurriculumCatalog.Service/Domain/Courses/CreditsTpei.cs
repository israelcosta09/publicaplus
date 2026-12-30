using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

[ValueObject]
public readonly record struct CreditsTpei
{
    public short Theory { get; }
    public short Practice { get; }
    public short Extension { get; }
    public short Individual { get; }

    public int CpCredits => Theory + Practice + Extension;

    public CreditsTpei(short theory, short practice, short extension, short individual)
    {
        if (theory < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(theory), "Theory credits cannot be negative.");
        }

        if (practice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(practice), "Practice credits cannot be negative.");
        }

        if (extension < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(extension), "Extension credits cannot be negative.");
        }

        if (individual < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(individual), "Individual credits cannot be negative.");
        }

        Theory = theory;
        Practice = practice;
        Extension = extension;
        Individual = individual;
    }

    public override string ToString() => $"{Theory}-{Practice}-{Extension}-{Individual}";
}
