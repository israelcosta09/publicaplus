using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;

namespace PublicaPlus.StudyNotebook.Service.Syntactic.Persistence.Configurations;

public sealed class VideoBookmarkConfiguration : IEntityTypeConfiguration<VideoBookmark>
{
    public void Configure(EntityTypeBuilder<VideoBookmark> builder)
    {
        builder.ToTable("video_bookmarks");

        builder.HasKey(b => b.Id)
            .HasName("pk_video_bookmarks");

        builder.Property(b => b.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => VideoBookmarkId.From(value))
            .ValueGeneratedNever();

        builder.Property(b => b.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(b => b.StudentId)
            .HasDatabaseName("ix_video_bookmarks_student_id");

        builder.Property(b => b.NotebookPageId)
            .HasColumnName("notebook_page_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? NotebookPageId.From(value.Value) : null);

        builder.HasIndex(b => b.NotebookPageId)
            .HasDatabaseName("ix_video_bookmarks_notebook_page_id");

        builder.Property(b => b.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(b => b.CourseCode)
            .HasDatabaseName("ix_video_bookmarks_course_code");

        builder.Property(b => b.VideoUrl)
            .HasColumnName("video_url")
            .HasColumnType("varchar(500)")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(b => b.Title)
            .HasColumnName("title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(b => b.TimestampSeconds)
            .HasColumnName("timestamp_seconds")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(b => b.ConceptNote)
            .HasColumnName("concept_note")
            .HasColumnType("varchar(1000)")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(b => b.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(b => b.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
