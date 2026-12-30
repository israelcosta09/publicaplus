using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.CourseCuration.Service.Domain.Events;

public sealed record CourseCurated(
    CuratedCourseId CuratedCourseId,
    StudentId StudentId,
    string CourseCode,
    string CourseName,
    string Quarter,
    SyllabusSource SyllabusSource,
    DateTimeOffset OccurredAt);
