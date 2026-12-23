using Mealify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Mealify.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var menu = modelBuilder.Entity<MenuItem>();
        menu.HasKey(m => m.Id);
        menu.HasIndex(m => m.Slug).IsUnique();
        menu.Property(m => m.Slug).HasMaxLength(80).IsRequired();
        menu.Property(m => m.Name).HasMaxLength(120).IsRequired();
        menu.Property(m => m.Description).HasMaxLength(400).IsRequired();
        menu.Property(m => m.ImageUrl).HasMaxLength(300).IsRequired();
        menu.Property(m => m.Category).HasMaxLength(60).IsRequired();

        var message = modelBuilder.Entity<Message>();
        message.HasKey(m => m.Id);
        message.Property(m => m.Name).HasMaxLength(120).IsRequired();
        message.Property(m => m.Email).HasMaxLength(254).IsRequired();
        message.Property(m => m.Subject).HasMaxLength(160).IsRequired();
        message.Property(m => m.Body).HasMaxLength(4000).IsRequired();
        message.Property(m => m.RemoteAddress).HasMaxLength(64);
        message.HasIndex(m => m.CreatedAt);

        var subscriber = modelBuilder.Entity<Subscriber>();
        subscriber.HasKey(s => s.Id);
        subscriber.Property(s => s.Email).HasMaxLength(254).IsRequired();
        // One address, one row: the database decides, not the check before the insert.
        subscriber.HasIndex(s => s.Email).IsUnique();
    }
}
