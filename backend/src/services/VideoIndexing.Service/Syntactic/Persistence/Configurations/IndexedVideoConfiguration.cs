using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;

namespace PublicaPlus.VideoIndexing.Service.Syntactic.Persistence.Configurations;

public sealed class IndexedVideoConfiguration : IEntityTypeConfiguration<IndexedVideo>
{
    public void Configure(EntityTypeBuilder<IndexedVideo> builder)
    {
        builder.ToTable("indexed_videos");

        builder.HasKey(v => v.Id)
            .HasName("pk_indexed_videos");

        builder.Property(v => v.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => VideoIndexId.From(value))
            .ValueGeneratedNever();

        builder.Property(v => v.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(v => v.StudentId)
            .HasDatabaseName("ix_indexed_videos_student_id");

        builder.Property(v => v.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(v => v.CourseCode)
            .HasDatabaseName("ix_indexed_videos_course_code");

        builder.Property(v => v.ConceptTitle)
            .HasColumnName("concept_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(v => v.VideoUrl)
            .HasColumnName("video_url")
            .HasColumnType("varchar(1000)")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(v => v.VideoTitle)
            .HasColumnName("video_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(v => v.TimestampSeconds)
            .HasColumnName("timestamp_seconds")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(v => v.Note)
            .HasColumnName("note")
            .HasColumnType("varchar(2000)")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(v => v.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
