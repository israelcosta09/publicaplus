using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Events;

public sealed record DegreePlanCreated(
    DegreePlanId DegreePlanId,
    StudentId StudentId,
    InterdisciplinaryDegree InterdisciplinaryDegree,
    string SpecificDegree,
    AcademicQuarter CurrentQuarter,
    OnboardingMode OnboardingMode,
    DateTimeOffset OccurredAt);
