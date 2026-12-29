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

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id")
            .HasConversion(
                id => id.Value,
                value => ReminderId.From(value))
            .ValueGeneratedNever();

        builder.Property(r => r.StudentId)
            .HasColumnName("student_id")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.Property(r => r.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(r => r.Description)
            .HasColumnName("description")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(r => r.Type)
            .HasColumnName("type")
            .HasMaxLength(50)
            .HasConversion(
                type => type.Code,
                code => ReminderType.From(code))
            .IsRequired();

        builder.Property(r => r.ScheduledFor)
            .HasColumnName("scheduled_for")
            .IsRequired();

        builder.Property(r => r.Completed)
            .HasColumnName("completed")
            .IsRequired();

        builder.Property(r => r.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(r => r.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Ignore(r => r.EmittedEvents);
    }
}
