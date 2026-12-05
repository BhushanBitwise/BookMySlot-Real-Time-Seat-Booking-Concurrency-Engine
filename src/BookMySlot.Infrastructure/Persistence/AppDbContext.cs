using BookMySlot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookMySlot.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<EventSession> EventSessions => Set<EventSession>();
    public DbSet<SeatSlot> SeatSlots => Set<SeatSlot>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<EventSession>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<SeatSlot>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => new { s.EventSessionId, s.SeatNumber }).IsUnique();
            entity.Property(s => s.SeatNumber).HasMaxLength(10).IsRequired();

            // Maps to PostgreSQL xmin system column for optimistic concurrency
            entity.Property(s => s.Version).IsRowVersion();

            entity.HasOne(s => s.EventSession)
                  .WithMany(e => e.SeatSlots)
                  .HasForeignKey(s => s.EventSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Amount).HasPrecision(10, 2);

            entity.HasOne(b => b.User)
                  .WithMany(u => u.Bookings)
                  .HasForeignKey(b => b.UserId);

            entity.HasOne(b => b.SeatSlot)
                  .WithMany()
                  .HasForeignKey(b => b.SeatSlotId);
        });
    }
}