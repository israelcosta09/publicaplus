using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;

namespace PublicaPlus.StudyNotebook.Service.Syntactic.Persistence.Configurations;

public sealed class NotebookPageConfiguration : IEntityTypeConfiguration<NotebookPage>
{
    public void Configure(EntityTypeBuilder<NotebookPage> builder)
    {
        builder.ToTable("notebook_pages");

        builder.HasKey(p => p.Id)
            .HasName("pk_notebook_pages");

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => NotebookPageId.From(value))
            .ValueGeneratedNever();

        builder.Property(p => p.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(p => p.StudentId)
            .HasDatabaseName("ix_notebook_pages_student_id");

        builder.Property(p => p.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(p => p.ConceptTitle)
            .HasColumnName("concept_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.OrderIndex)
            .HasColumnName("order_index")
            .HasColumnType("integer")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(p => p.SceneJson)
            .HasColumnName("scene_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(p => p.LatexBlocksJson)
            .HasColumnName("latex_blocks_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(p => p.VideoUrl)
            .HasColumnName("video_url")
            .HasColumnType("varchar(500)")
            .HasMaxLength(500);

        builder.Property(p => p.VideoTimestampSeconds)
            .HasColumnName("video_timestamp_seconds")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
