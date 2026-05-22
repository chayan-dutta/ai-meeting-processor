using AIMeetingProcessor.Worker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIMeetingProcessor.Worker.Infrastructure.JobDatabaseContext;

public class MomGeneratorDbContext(
    DbContextOptions<MomGeneratorDbContext> options) : DbContext(options)
{
    public DbSet<MeetingJob> MeetingJobs => Set<MeetingJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MeetingJob>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.Status);

            entity.Property(x => x.OriginalFileName)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(x => x.StoredFileName)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();
        });
    }
}
