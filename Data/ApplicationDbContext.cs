using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SecurityNorms.Models;

namespace SecurityNorms.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Standard> Standards => Set<Standard>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SubCategory> SubCategories => Set<SubCategory>();
    public DbSet<VerificationItem> VerificationItems => Set<VerificationItem>();
    public DbSet<AuditSession> AuditSessions => Set<AuditSession>();
    public DbSet<AuditResult> AuditResults => Set<AuditResult>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Fix MySQL key length for Identity string primary keys (utf8mb4: 4 bytes/char, limit ~191 chars for indexes)
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.Id).HasMaxLength(127);
            e.Property(u => u.Email).HasMaxLength(127);
            e.Property(u => u.NormalizedEmail).HasMaxLength(127);
            e.Property(u => u.UserName).HasMaxLength(127);
            e.Property(u => u.NormalizedUserName).HasMaxLength(127);
        });
        builder.Entity<IdentityRole>(e =>
        {
            e.Property(r => r.Id).HasMaxLength(127);
            e.Property(r => r.Name).HasMaxLength(127);
            e.Property(r => r.NormalizedName).HasMaxLength(127);
        });
        builder.Entity<IdentityUserRole<string>>(e =>
        {
            e.Property(r => r.UserId).HasMaxLength(127);
            e.Property(r => r.RoleId).HasMaxLength(127);
        });
        builder.Entity<IdentityUserLogin<string>>(e =>
        {
            e.Property(l => l.LoginProvider).HasMaxLength(127);
            e.Property(l => l.ProviderKey).HasMaxLength(127);
            e.Property(l => l.UserId).HasMaxLength(127);
        });
        builder.Entity<IdentityUserClaim<string>>(e =>
        {
            e.Property(c => c.UserId).HasMaxLength(127);
        });
        builder.Entity<IdentityUserToken<string>>(e =>
        {
            e.Property(t => t.UserId).HasMaxLength(127);
            e.Property(t => t.LoginProvider).HasMaxLength(127);
            e.Property(t => t.Name).HasMaxLength(127);
        });
        builder.Entity<IdentityRoleClaim<string>>(e =>
        {
            e.Property(c => c.RoleId).HasMaxLength(127);
        });

        builder.Entity<Standard>(e =>
        {
            e.HasIndex(x => x.ImportedByUserId);
            e.HasMany(x => x.Categories).WithOne(x => x.Standard).HasForeignKey(x => x.StandardId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Category>(e =>
        {
            e.HasIndex(x => x.StandardId);
            e.HasMany(x => x.SubCategories).WithOne(x => x.Category).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SubCategory>(e =>
        {
            e.HasIndex(x => x.CategoryId);
            e.HasMany(x => x.VerificationItems).WithOne(x => x.SubCategory).HasForeignKey(x => x.SubCategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VerificationItem>(e =>
        {
            e.HasIndex(x => x.SubCategoryId);
        });

        builder.Entity<AuditSession>(e =>
        {
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.StandardId);
            e.HasMany(x => x.AuditResults).WithOne(x => x.AuditSession).HasForeignKey(x => x.AuditSessionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AuditResult>(e =>
        {
            e.HasIndex(x => x.AuditSessionId);
            e.HasIndex(x => x.VerificationItemId);
        });
    }
}
