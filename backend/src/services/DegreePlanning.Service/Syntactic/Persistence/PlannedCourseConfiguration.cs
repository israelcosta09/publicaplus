using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;

public sealed class PlannedCourseConfiguration : IEntityTypeConfiguration<PlannedCourse>
{
    public void Configure(EntityTypeBuilder<PlannedCourse> builder)
    {
        builder.ToTable("planned_courses");

        builder.HasKey(c => c.Id)
            .HasName("pk_planned_courses");

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => PlannedCourseId.From(value))
            .ValueGeneratedNever();

        builder.Property(c => c.DegreePlanId)
            .HasColumnName("degree_plan_id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => DegreePlanId.From(value))
            .IsRequired();

        builder.Property(c => c.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(c => c.StudentId)
            .HasDatabaseName("ix_planned_courses_student_id");

        builder.Property(c => c.CourseCode)
            .HasColumnName("course_code__value")
            .HasMaxLength(20)
            .HasConversion(v => v.Value, raw => CourseCode.From(raw))
            .IsRequired();

        builder.Property(c => c.CourseName)
            .HasColumnName("course_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Quarter)
            .HasColumnName("quarter__value")
            .HasMaxLength(10)
            .HasConversion(v => v.Value, raw => AcademicQuarter.From(raw))
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status__value")
            .HasMaxLength(20)
            .HasConversion(v => v.Value, raw => CourseStatus.From(raw))
            .IsRequired();

        builder.Property(c => c.Grade)
            .HasColumnName("grade__value")
            .HasMaxLength(5)
            .HasConversion(
                v => v.HasValue ? v.Value.Value : null,
                raw => string.IsNullOrWhiteSpace(raw) ? null : CourseGrade.From(raw));

        builder.ComplexProperty(c => c.Credits, credits =>
        {
            credits.Property(t => t.Theory)
                .HasColumnName("credits__theory")
                .IsRequired();
            credits.Property(t => t.Practice)
                .HasColumnName("credits__practice")
                .IsRequired();
            credits.Property(t => t.Extension)
                .HasColumnName("credits__extension")
                .IsRequired();
            credits.Property(t => t.Individual)
                .HasColumnName("credits__individual")
                .IsRequired();
        });
    }
}
