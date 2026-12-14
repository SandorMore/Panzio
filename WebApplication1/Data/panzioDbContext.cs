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
        }
    }
}
