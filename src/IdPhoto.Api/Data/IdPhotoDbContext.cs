using IdPhoto.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace IdPhoto.Api.Data;

public sealed class IdPhotoDbContext(DbContextOptions<IdPhotoDbContext> options) : DbContext(options)
{
    public DbSet<PhotoJob> PhotoJobs => Set<PhotoJob>();

    public DbSet<PhotoFile> PhotoFiles => Set<PhotoFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PhotoJob>(entity =>
        {
            entity.HasKey(job => job.Id);
            entity.HasIndex(job => job.PublicId).IsUnique();
            entity.Property(job => job.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(job => job.TargetDocumentType).HasMaxLength(64);
            entity.Property(job => job.FailureReason).HasMaxLength(1024);

            entity.HasOne(job => job.OriginalFile)
                .WithMany()
                .HasForeignKey(job => job.OriginalFileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(job => job.PreviewFile)
                .WithMany()
                .HasForeignKey(job => job.PreviewFileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(job => job.DigitalOutputFile)
                .WithMany()
                .HasForeignKey(job => job.DigitalOutputFileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(job => job.PrintSheetFile)
                .WithMany()
                .HasForeignKey(job => job.PrintSheetFileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(job => job.Files)
                .WithOne(file => file.PhotoJob)
                .HasForeignKey(file => file.PhotoJobId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PhotoFile>(entity =>
        {
            entity.HasKey(file => file.Id);
            entity.Property(file => file.Kind).HasConversion<string>().HasMaxLength(32);
            entity.Property(file => file.StoragePath).HasMaxLength(512);
            entity.Property(file => file.ContentType).HasMaxLength(128);
            entity.Property(file => file.FileName).HasMaxLength(255);
            entity.Property(file => file.Sha256).HasMaxLength(64);
        });
    }
}
