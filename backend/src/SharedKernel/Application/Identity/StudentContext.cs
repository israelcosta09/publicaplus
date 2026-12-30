using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.SharedKernel.Application.Identity;

public sealed class StudentContext
{
    public StudentId? CurrentStudentId { get; set; }

    public bool IsAuthenticated => CurrentStudentId is not null;
}
