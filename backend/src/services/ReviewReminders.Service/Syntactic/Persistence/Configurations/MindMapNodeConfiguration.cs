using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.ReviewReminders.Service.Domain.MindMap;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Syntactic.Persistence.Configurations;

public sealed class MindMapNodeConfiguration : IEntityTypeConfiguration<MindMapNode>
{
    public void Configure(EntityTypeBuilder<MindMapNode> builder)
    {
        builder.ToTable("mind_map_nodes");

        builder.HasKey(n => n.Id)
            .HasName("pk_mind_map_nodes");

        builder.Property(n => n.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => MindMapNodeId.From(value))
            .ValueGeneratedNever();

        builder.Property(n => n.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(n => n.StudentId)
            .HasDatabaseName("ix_mind_map_nodes_student_id");

        builder.Property(n => n.CourseCode)
            .HasColumnName("course_code")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(n => n.CourseCode)
            .HasDatabaseName("ix_mind_map_nodes_course_code");

        builder.Property(n => n.ConceptTitle)
            .HasColumnName("concept_title")
            .HasColumnType("varchar(200)")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.ParentNodeId)
            .HasColumnName("parent_node_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? MindMapNodeId.From(value.Value) : (MindMapNodeId?)null);

        builder.HasIndex(n => n.ParentNodeId)
            .HasDatabaseName("ix_mind_map_nodes_parent_node_id");

        builder.Property(n => n.MasteryStatus)
            .HasColumnName("mastery_status__value")
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .HasConversion(
                status => status.Code,
                code => MasteryStatus.From(code))
            .IsRequired();

        builder.Property(n => n.Notes)
            .HasColumnName("notes")
            .HasColumnType("varchar(2000)")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(n => n.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
