using Microsoft.EntityFrameworkCore;
using PublicaPlus.DocumentManagement.Service.Domain.Documents;
using PublicaPlus.DocumentManagement.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.DocumentManagement.Service.Syntactic.Persistence;

public sealed class DocumentManagementDbContext(DbContextOptions<DocumentManagementDbContext> options) : DbContext(options)
{
    public DbSet<StoredDocument> StoredDocuments => Set<StoredDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new StoredDocumentConfiguration());
    }
}
