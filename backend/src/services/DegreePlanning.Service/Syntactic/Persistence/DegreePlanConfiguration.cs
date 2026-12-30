using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.DegreePlanning.Service.Domain.Planning;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Syntactic.Persistence;

public sealed class DegreePlanConfiguration : IEntityTypeConfiguration<DegreePlan>
{
    public void Configure(EntityTypeBuilder<DegreePlan> builder)
    {
        builder.ToTable("degree_plans");

        builder.HasKey(p => p.Id)
            .HasName("pk_degree_plans");

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => DegreePlanId.From(value))
            .ValueGeneratedNever();

        builder.Property(p => p.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(id => id.Value, value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(p => p.StudentId)
            .IsUnique()
            .HasDatabaseName("uq_degree_plans_student_id");

        builder.Property(p => p.InterdisciplinaryDegree)
            .HasColumnName("interdisciplinary_degree__value")
            .HasMaxLength(10)
            .HasConversion(v => v.Value, raw => InterdisciplinaryDegree.From(raw))
            .IsRequired();

        builder.Property(p => p.SpecificDegree)
            .HasColumnName("specific_degree")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.CurrentQuarter)
            .HasColumnName("current_quarter__value")
            .HasMaxLength(10)
            .HasConversion(v => v.Value, raw => AcademicQuarter.From(raw))
            .IsRequired();

        builder.Property(p => p.OnboardingMode)
            .HasColumnName("onboarding_mode__value")
            .HasMaxLength(20)
            .HasConversion(v => v.Value, raw => OnboardingMode.From(raw))
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz");

        builder.HasMany(p => p.Courses)
            .WithOne()
            .HasForeignKey(c => c.DegreePlanId)
            .HasConstraintName("fk_planned_courses_degree_plans_degree_plan_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(p => p.EmittedEvents);
    }
}
