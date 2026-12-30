using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DocumentManagement.Service.Syntactic.Persistence.Configurations;

public sealed class StoredDocumentConfiguration : IEntityTypeConfiguration<StoredDocument>
{
    public void Configure(EntityTypeBuilder<StoredDocument> builder)
    {
        builder.ToTable("stored_documents");

        builder.HasKey(d => d.Id)
            .HasName("pk_stored_documents");

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => DocumentId.From(value))
            .ValueGeneratedNever();

        builder.Property(d => d.StudentId)
            .HasColumnName("student_id")
            .HasColumnType("uuid")
            .HasConversion(
                id => id.Value,
                value => StudentId.From(value))
            .IsRequired();

        builder.HasIndex(d => d.StudentId)
            .HasDatabaseName("ix_stored_documents_student_id");

        builder.Property(d => d.Category)
            .HasColumnName("category__value")
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .HasConversion(
                category => category.Value,
                value => DocumentCategory.From(value))
            .IsRequired();

        builder.HasIndex(d => d.Category)
            .HasDatabaseName("ix_stored_documents_category");

        builder.Property(d => d.FileName)
            .HasColumnName("file_name")
            .HasColumnType("varchar(255)")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(d => d.ContentType)
            .HasColumnName("content_type")
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(d => d.SizeBytes)
            .HasColumnName("size_bytes")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(d => d.StorageKey)
            .HasColumnName("storage_key")
            .HasColumnType("varchar(500)")
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(d => d.StorageKey)
            .IsUnique()
            .HasDatabaseName("uq_stored_documents_storage_key");

        builder.Property(d => d.ExpiresAt)
            .HasColumnName("expires_at")
            .HasColumnType("timestamptz");

        builder.Property(d => d.DisposedAt)
            .HasColumnName("disposed_at")
            .HasColumnType("timestamptz");

        builder.Property(d => d.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();
    }
}
