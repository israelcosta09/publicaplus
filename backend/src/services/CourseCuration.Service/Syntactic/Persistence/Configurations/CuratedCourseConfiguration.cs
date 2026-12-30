using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.CourseCuration.Service.Syntactic.Persistence.Configurations;

public sealed class CuratedCourseConfiguration : IEntityTypeConfiguration<CuratedCourse>
{
    public void Configure(EntityTypeBuilder<CuratedCourse> builder)
    {
        builder.ToTable("curated_courses");

        builder.HasKey(c => c.Id)
            .HasName("pk_curated_courses");

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => CuratedCourseId.From(value))
            .ValueGeneratedNever();

        builder.Property(c => c.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(c => c.StudentId)
            .HasDatabaseName("ix_curated_courses_student_id");

        builder.Property(c => c.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(c => c.CourseName)
            .HasColumnName("course_name")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Quarter)
            .HasColumnName("quarter")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(c => c.SyllabusSource)
            .HasColumnName("syllabus_source__value")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .HasConversion(
                source => source.Code,
                code => SyllabusSource.From(code))
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasMany(c => c.Concepts)
            .WithOne()
            .HasForeignKey(concept => concept.CuratedCourseId)
            .HasConstraintName("fk_course_concepts_curated_courses_curated_course_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(c => c.EmittedEvents);
    }
}
