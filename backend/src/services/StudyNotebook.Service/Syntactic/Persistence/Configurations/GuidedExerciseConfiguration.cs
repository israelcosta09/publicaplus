using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;

namespace PublicaPlus.StudyNotebook.Service.Syntactic.Persistence.Configurations;

public sealed class GuidedExerciseConfiguration : IEntityTypeConfiguration<GuidedExercise>
{
    public void Configure(EntityTypeBuilder<GuidedExercise> builder)
    {
        builder.ToTable("guided_exercises");

        builder.HasKey(e => e.Id)
            .HasName("pk_guided_exercises");

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => GuidedExerciseId.From(value))
            .ValueGeneratedNever();

        builder.Property(e => e.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(e => e.StudentId)
            .HasDatabaseName("ix_guided_exercises_student_id");

        builder.Property(e => e.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(e => e.CourseCode)
            .HasDatabaseName("ix_guided_exercises_course_code");

        builder.Property(e => e.ConceptTitle)
            .HasColumnName("concept_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Prompt)
            .HasColumnName("prompt")
            .HasColumnType("varchar(4000)")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(e => e.ExpectedKeySteps)
            .HasColumnName("expected_key_steps")
            .HasColumnType("varchar(4000)")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(e => e.StudentAnswerText)
            .HasColumnName("student_answer_text")
            .HasColumnType("varchar(8000)")
            .HasMaxLength(8000);

        builder.Property(e => e.OcrImageBase64)
            .HasColumnName("ocr_image_base64")
            .HasColumnType("text");

        builder.Property(e => e.DiagnosticFeedback)
            .HasColumnName("diagnostic_feedback")
            .HasColumnType("text");

        builder.Property(e => e.MasteryStatus)
            .HasColumnName("mastery_status")
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
