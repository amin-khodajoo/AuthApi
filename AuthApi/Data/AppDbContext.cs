using AuthApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options
    ) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.Email)
                  .IsUnique();

            entity.Property(x => x.Email)
                  .HasMaxLength(256)
                  .IsRequired();

            entity.Property(x => x.FullName)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(x => x.PasswordHash)
                  .IsRequired();

            entity.Property(x => x.Role)
                  .HasMaxLength(20)
                  .IsRequired();
        });
    }
}