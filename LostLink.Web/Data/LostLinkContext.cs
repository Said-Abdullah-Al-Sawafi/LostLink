using LostLink.Models;
using Microsoft.EntityFrameworkCore;

namespace LostLink.Data;

// Entity Framework access to every table and the view created by Database/Setup.sql.
public class LostLinkContext(DbContextOptions<LostLinkContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LostItem> LostItems => Set<LostItem>();
    public DbSet<FoundItem> FoundItems => Set<FoundItem>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ReportDirectoryEntry> ReportDirectory => Set<ReportDirectoryEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>(user =>
        {
            user.ToTable("Users");
            user.Property(u => u.Username).HasMaxLength(40);
            user.Property(u => u.PasswordHash).HasMaxLength(512);
            user.Property(u => u.Email).HasMaxLength(100);
            user.Property(u => u.Phone).HasMaxLength(25);
            user.HasIndex(u => u.Username).IsUnique();
            user.HasIndex(u => u.Email).IsUnique();
        });

        model.Entity<LostItem>(lost =>
        {
            lost.ToTable("LostItems");
            lost.Property(l => l.OwnerName).HasMaxLength(60);
            lost.Property(l => l.ContactEmail).HasMaxLength(100);
            lost.Property(l => l.Colour).HasMaxLength(30);
            lost.Property(l => l.Brand).HasMaxLength(30);
            lost.Property(l => l.Location).HasMaxLength(60);
            lost.Property(l => l.Description).HasMaxLength(400);
            lost.Property(l => l.DateLost).HasColumnType("date");
            lost.Property(l => l.ReportedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            lost.HasOne(l => l.User).WithMany(u => u.LostItems)
                .HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<FoundItem>(found =>
        {
            found.ToTable("FoundItems");
            found.Property(f => f.FinderName).HasMaxLength(60);
            found.Property(f => f.ContactEmail).HasMaxLength(100);
            found.Property(f => f.Colour).HasMaxLength(30);
            found.Property(f => f.Brand).HasMaxLength(30);
            found.Property(f => f.Location).HasMaxLength(60);
            found.Property(f => f.Description).HasMaxLength(400);
            found.Property(f => f.SecretQuestion).HasMaxLength(200);
            found.Property(f => f.SecretAnswer).HasMaxLength(200);
            found.Property(f => f.PickupPoint).HasMaxLength(100);
            found.Property(f => f.DateFound).HasColumnType("date");
            found.Property(f => f.ReportedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            found.HasOne(f => f.User).WithMany(u => u.FoundItems)
                .HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Claim>(claim =>
        {
            claim.ToTable("Claims");
            claim.Property(c => c.ClaimantName).HasMaxLength(60);
            claim.Property(c => c.ClaimantEmail).HasMaxLength(100);
            claim.Property(c => c.AnswerGiven).HasMaxLength(200);
            claim.Property(c => c.SubmittedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            claim.HasOne(c => c.User).WithMany(u => u.Claims)
                .HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
            claim.HasOne(c => c.FoundItem).WithMany(f => f.Claims)
                .HasForeignKey(c => c.FoundItemId).OnDelete(DeleteBehavior.Restrict);
            claim.HasOne(c => c.LostItem).WithMany(l => l.Claims)
                .HasForeignKey(c => c.LostItemId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ReportDirectoryEntry>().HasNoKey().ToView("ReportDirectory");
    }
}
