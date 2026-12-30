using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ActiveValidation.Service.Syntactic.Persistence.Configurations;

public sealed class FeynmanSessionConfiguration : IEntityTypeConfiguration<FeynmanSession>
{
    public void Configure(EntityTypeBuilder<FeynmanSession> builder)
    {
        builder.ToTable("feynman_sessions");

        builder.HasKey(s => s.Id)
            .HasName("pk_feynman_sessions");

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => FeynmanSessionId.From(value))
            .ValueGeneratedNever();

        builder.Property(s => s.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(s => s.StudentId)
            .HasDatabaseName("ix_feynman_sessions_student_id");

        builder.Property(s => s.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(s => s.CourseCode)
            .HasDatabaseName("ix_feynman_sessions_course_code");

        builder.Property(s => s.ConceptTitle)
            .HasColumnName("concept_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.StudentExplanation)
            .HasColumnName("student_explanation")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(s => s.ClarityScore)
            .HasColumnName("clarity_score")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(s => s.MasteryLevel)
            .HasColumnName("mastery_level__value")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .HasConversion(
                level => level.Value,
                value => MasteryLevel.From(value))
            .IsRequired();

        builder.Property(s => s.FeedbackSummary)
            .HasColumnName("feedback_summary")
            .HasColumnType("varchar(2000)")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(s => s.GuidingQuestion)
            .HasColumnName("guiding_question")
            .HasColumnType("varchar(500)")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(s => s.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
