using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data
{
    public class panzioDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
    {
        public panzioDbContext(DbContextOptions<panzioDbContext> options) : base(options)
        {

        }

        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<RoomType> RoomTypes { get; set; }
        public DbSet<AdditionalService> AdditionalServices { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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

            modelBuilder.Entity<Guest>()
                .HasIndex(g => g.UserId)
                .IsUnique();

            modelBuilder.Entity<Guest>()
                .HasOne(guest => guest.User)
                .WithOne(user => user.Guest)
                .HasForeignKey<Guest>(guest => guest.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(token => token.TokenHash).IsUnique();
                entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
                entity.HasOne(token => token.User)
                    .WithMany()
                    .HasForeignKey(token => token.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AdditionalService>()
                .HasIndex(service => service.Name)
                .IsUnique();

            modelBuilder.SharedTypeEntity<Dictionary<string, object>>("AdditionalServiceBooking", entity =>
            {
                entity.IndexerProperty<int>("AdditionalServicesId");
                entity.IndexerProperty<int>("BookingsId");
                entity.HasKey("AdditionalServicesId", "BookingsId");
                entity.HasIndex("BookingsId");
                entity.HasOne<AdditionalService>()
                    .WithMany()
                    .HasForeignKey("AdditionalServicesId")
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<Booking>()
                    .WithMany()
                    .HasForeignKey("BookingsId")
                    .OnDelete(DeleteBehavior.Cascade);
            });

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
