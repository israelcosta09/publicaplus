using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;

public sealed class AdjustmentHistoryEntryConfiguration : IEntityTypeConfiguration<AdjustmentHistoryEntry>
{
    public void Configure(EntityTypeBuilder<AdjustmentHistoryEntry> builder)
    {
        builder.ToTable("adjustment_history_entries");

        builder.HasKey(h => h.Id)
            .HasName("pk_adjustment_history_entries");

        builder.Property(h => h.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => AdjustmentHistoryId.From(value))
            .ValueGeneratedNever();

        builder.Property(h => h.DegreePlanId)
            .HasColumnName("degree_plan_id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => DegreePlanId.From(value))
            .IsRequired();

        builder.HasIndex(h => h.DegreePlanId)
            .HasDatabaseName("ix_adjustment_history_entries_degree_plan_id");

        builder.Property(h => h.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(h => h.StudentId)
            .HasDatabaseName("ix_adjustment_history_entries_student_id");

        builder.Property(h => h.ActionType)
            .HasColumnName("action_type")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(h => h.ReasonStatus)
            .HasColumnName("reason_status")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(h => h.CourseCode)
            .HasColumnName("course_code__value")
            .HasMaxLength(20)
            .HasConversion(v => v.Value, raw => CourseCode.From(raw))
            .IsRequired();

        builder.Property(h => h.CourseName)
            .HasColumnName("course_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(h => h.OriginQuarter)
            .HasColumnName("origin_quarter__value")
            .HasMaxLength(10)
            .HasConversion(v => v.Value, raw => AcademicQuarter.From(raw))
            .IsRequired();

        builder.Property(h => h.TargetQuarter)
            .HasColumnName("target_quarter__value")
            .HasMaxLength(10)
            .HasConversion(v => v.Value, raw => AcademicQuarter.From(raw))
            .IsRequired();

        builder.Property(h => h.ChainDetails)
            .HasColumnName("chain_details")
            .IsRequired();

        builder.Property(h => h.UndoSnapshotJson)
            .HasColumnName("undo_snapshot_json")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(h => h.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
