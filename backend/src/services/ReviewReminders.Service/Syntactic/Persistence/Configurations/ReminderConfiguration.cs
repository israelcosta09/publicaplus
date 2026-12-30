using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Syntactic.Persistence.Configurations;

public sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> builder)
    {
        builder.ToTable("reminders");

        builder.HasKey(r => r.Id)
            .HasName("pk_reminders");

        builder.Property(r => r.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => ReminderId.From(value))
            .ValueGeneratedNever();

        builder.Property(r => r.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(r => r.StudentId)
            .HasDatabaseName("ix_reminders_student_id");

        builder.Property(r => r.Title)
            .HasColumnName("title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(r => r.Description)
            .HasColumnName("description")
            .HasColumnType("varchar(1000)")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(r => r.CourseName)
            .HasColumnName("course_name")
            .HasColumnType("varchar(120)")
            .HasMaxLength(120);

        builder.Property(r => r.Type)
            .HasColumnName("type__value")
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .HasConversion(
                type => type.Code,
                code => ReminderType.From(code))
            .IsRequired();

        builder.Property(r => r.ScheduledFor)
            .HasColumnName("scheduled_for")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(r => r.ScheduledFor)
            .HasDatabaseName("ix_reminders_scheduled_for");

        builder.Property(r => r.Completed)
            .HasColumnName("completed")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(r => r.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(r => r.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");

        builder.Ignore(r => r.EmittedEvents);
    }
}
