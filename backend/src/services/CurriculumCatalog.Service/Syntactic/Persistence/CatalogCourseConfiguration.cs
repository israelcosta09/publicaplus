using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.CurriculumCatalog.Service.Domain.Courses;

namespace PublicaPlus.CurriculumCatalog.Service.Syntactic.Persistence;

public sealed class CatalogCourseConfiguration : IEntityTypeConfiguration<CatalogCourse>
{
    public void Configure(EntityTypeBuilder<CatalogCourse> builder)
    {
        builder.ToTable("catalog_courses");

        builder.HasKey(c => c.Id)
            .HasName("pk_catalog_courses");

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .HasConversion(id => id.Value, value => CourseId.From(value))
            .ValueGeneratedNever();

        builder.Property(c => c.Code)
            .HasColumnName("code__value")
            .HasMaxLength(32)
            .HasConversion(code => code.Value, value => CourseCode.From(value))
            .IsRequired();

        builder.HasIndex(c => c.Code)
            .IsUnique()
            .HasDatabaseName("uq_catalog_courses_code");

        builder.Property(c => c.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Category)
            .HasColumnName("category__value")
            .HasMaxLength(64)
            .HasConversion(category => category.Code, value => CourseCategory.From(value))
            .IsRequired();

        builder.HasIndex(c => c.Category)
            .HasDatabaseName("ix_catalog_courses_category__value");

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

        builder.Property(c => c.OfferedQ1)
            .HasColumnName("offered_q1")
            .IsRequired();

        builder.Property(c => c.OfferedQ2)
            .HasColumnName("offered_q2")
            .IsRequired();

        builder.Property(c => c.OfferedQ3)
            .HasColumnName("offered_q3")
            .IsRequired();

        builder.Property(c => c.ReallocationPriority)
            .HasColumnName("reallocation_priority");

        builder.Property(c => c.CourseClassifications)
            .HasColumnName("course_classifications")
            .HasMaxLength(500);

        builder.Property(c => c.Syllabus)
            .HasColumnName("syllabus");
    }
}
