using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.CourseCuration.Service.Domain.Courses;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.CourseCuration.Service.Syntactic.Persistence.Configurations;

public sealed class CourseConceptConfiguration : IEntityTypeConfiguration<CourseConcept>
{
    public void Configure(EntityTypeBuilder<CourseConcept> builder)
    {
        builder.ToTable("course_concepts");

        builder.HasKey(c => c.Id)
            .HasName("pk_course_concepts");

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => CourseConceptId.From(value))
            .ValueGeneratedNever();

        builder.Property(c => c.CuratedCourseId)
            .HasColumnName("curated_course_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => CuratedCourseId.From(value))
            .IsRequired();

        builder.HasIndex(c => c.CuratedCourseId)
            .HasDatabaseName("ix_course_concepts_curated_course_id");

        builder.Property(c => c.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(c => c.StudentId)
            .HasDatabaseName("ix_course_concepts_student_id");

        builder.Property(c => c.Title)
            .HasColumnName("title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.OrderIndex)
            .HasColumnName("order_index")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(c => c.Confirmed)
            .HasColumnName("confirmed")
            .HasColumnType("boolean")
            .IsRequired();
    }
}
