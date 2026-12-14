using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data
{
    public class panzioDbContext : DbContext
    {
        public panzioDbContext(DbContextOptions<panzioDbContext> options) : base(options)
        {

        }

        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<RoomType> RoomTypes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Egy foglaláshoz legfeljebb egy értékelés tartozhat (1:1)
            modelBuilder.Entity<Review>()
                .HasOne(r => r.Booking)
                .WithOne(b => b.Review)
                .HasForeignKey<Review>(r => r.BookingId);

            // Két szobának nem lehet ugyanaz a száma
            modelBuilder.Entity<Room>()
                .HasIndex(r => r.Number)
                .IsUnique();

            modelBuilder.Entity<RoomType>(entity =>
            {
                entity.HasIndex(rt => rt.Name).IsUnique();
                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_RoomTypes_Capacity", "\"Capacity\" BETWEEN 1 AND 10");
                    t.HasCheckConstraint("CK_RoomTypes_PricePerNight", "\"PricePerNight\" > 0");
                });
            });

            modelBuilder.Entity<Guest>()
                .HasIndex(g => g.Email)
                .IsUnique();

            modelBuilder.Entity<Booking>(entity =>
            {
                // Az állapot szövegként kerül az adatbázisba, hogy olvasható legyen
                entity.Property(b => b.Status)
                    .HasConversion<string>()
                    .HasMaxLength(20)
                    .HasDefaultValue(BookingStatus.Pending);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Bookings_Dates", "\"CheckOutDate\" > \"CheckInDate\"");
                    t.HasCheckConstraint("CK_Bookings_NumberOfGuests", "\"NumberOfGuests\" >= 1");
                    t.HasCheckConstraint("CK_Bookings_TotalPrice", "\"TotalPrice\" >= 0");
                    t.HasCheckConstraint("CK_Bookings_Status",
                        "\"Status\" IN ('Pending', 'Confirmed', 'CheckedIn', 'CheckedOut', 'Cancelled')");
                });
            });

            modelBuilder.Entity<Review>()
                .ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5"));

            modelBuilder.Seed();
        }
    }
}
