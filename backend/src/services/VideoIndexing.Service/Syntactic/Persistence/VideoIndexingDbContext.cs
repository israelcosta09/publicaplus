using Microsoft.EntityFrameworkCore;
using PublicaPlus.VideoIndexing.Service.Domain.Videos;
using PublicaPlus.VideoIndexing.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.VideoIndexing.Service.Syntactic.Persistence;

public sealed class VideoIndexingDbContext(DbContextOptions<VideoIndexingDbContext> options) : DbContext(options)
{
    public DbSet<IndexedVideo> IndexedVideos => Set<IndexedVideo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new IndexedVideoConfiguration());
    }
}
