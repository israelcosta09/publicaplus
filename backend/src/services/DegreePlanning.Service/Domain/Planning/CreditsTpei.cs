using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct CreditsTpei
{
    public int Theory { get; init; }
    public int Practice { get; init; }
    public int Extension { get; init; }
    public int Individual { get; init; }

    public int CpCredits => Theory + Practice + Extension;

    public CreditsTpei(int theory, int practice, int extension, int individual)
    {
        if (theory < 0 || practice < 0 || extension < 0 || individual < 0)
        {
            throw new ArgumentException("TPEI credit values cannot be negative.");
        }

        Theory = theory;
        Practice = practice;
        Extension = extension;
        Individual = individual;
    }

    public static CreditsTpei From(int theory, int practice, int extension, int individual) =>
        new(theory, practice, extension, individual);
}
