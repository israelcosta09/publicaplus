using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.ReviewReminders.Service.Domain.ExamReview;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Syntactic.Persistence.Configurations;

public sealed class ExamReviewSessionConfiguration : IEntityTypeConfiguration<ExamReviewSession>
{
    public void Configure(EntityTypeBuilder<ExamReviewSession> builder)
    {
        builder.ToTable("exam_review_sessions");

        builder.HasKey(s => s.Id)
            .HasName("pk_exam_review_sessions");

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => ExamReviewSessionId.From(value))
            .ValueGeneratedNever();

        builder.Property(s => s.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(s => s.StudentId)
            .HasDatabaseName("ix_exam_review_sessions_student_id");

        builder.Property(s => s.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(s => s.CourseCode)
            .HasDatabaseName("ix_exam_review_sessions_course_code");

        builder.Property(s => s.Title)
            .HasColumnName("title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.TargetExamDate)
            .HasColumnName("target_exam_date")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(s => s.TargetExamDate)
            .HasDatabaseName("ix_exam_review_sessions_target_exam_date");

        builder.Property(s => s.FocusConceptsJson)
            .HasColumnName("focus_concepts_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(s => s.Completed)
            .HasColumnName("completed")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(s => s.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamptz");
    }
}
