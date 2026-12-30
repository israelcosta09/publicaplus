using Microsoft.EntityFrameworkCore;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Domain.Notebook;
using PublicaPlus.StudyNotebook.Service.Domain.VideoBookmarks;
using PublicaPlus.StudyNotebook.Service.Syntactic.Persistence.Configurations;

namespace PublicaPlus.StudyNotebook.Service.Syntactic.Persistence;

public sealed class StudyNotebookDbContext(DbContextOptions<StudyNotebookDbContext> options) : DbContext(options)
{
    public DbSet<NotebookPage> NotebookPages => Set<NotebookPage>();

    public DbSet<VideoBookmark> VideoBookmarks => Set<VideoBookmark>();

    public DbSet<GuidedExercise> GuidedExercises => Set<GuidedExercise>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new NotebookPageConfiguration());
        modelBuilder.ApplyConfiguration(new VideoBookmarkConfiguration());
        modelBuilder.ApplyConfiguration(new GuidedExerciseConfiguration());
    }
}
