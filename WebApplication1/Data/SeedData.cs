using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data
{
    public static class SeedData
    {
        public static void Seed(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RoomType>().HasData(
                new RoomType { Id = 1, Name = "Egyágyas", Capacity = 1, PricePerNight = 12000, Description = "Kis szoba egy fő részére, saját fürdőszobával." },
                new RoomType { Id = 2, Name = "Kétágyas", Capacity = 2, PricePerNight = 18000, Description = "Franciaágyas vagy két külön ágyas szoba." },
                new RoomType { Id = 3, Name = "Családi", Capacity = 4, PricePerNight = 28000, Description = "Tágas szoba franciaággyal és két egyszemélyes ággyal." },
                new RoomType { Id = 4, Name = "Apartman", Capacity = 5, PricePerNight = 35000 }
            );

            modelBuilder.Entity<Room>().HasData(
                new Room { Id = 1, Number = 101, Floor = 1, RoomTypeId = 1, IsActive = true },
                new Room { Id = 2, Number = 102, Floor = 1, RoomTypeId = 1, IsActive = true },
                new Room { Id = 3, Number = 103, Floor = 1, RoomTypeId = 2, IsActive = true },
                new Room { Id = 4, Number = 104, Floor = 1, RoomTypeId = 2, IsActive = false },
                new Room { Id = 5, Number = 201, Floor = 2, RoomTypeId = 2, IsActive = true },
                new Room { Id = 6, Number = 202, Floor = 2, RoomTypeId = 3, IsActive = true },
                new Room { Id = 7, Number = 203, Floor = 2, RoomTypeId = 3, IsActive = true },
                new Room { Id = 8, Number = 301, Floor = 3, RoomTypeId = 4, IsActive = true },
                new Room { Id = 9, Number = 105, Floor = 1, RoomTypeId = 2, IsActive = true },
                new Room { Id = 10, Number = 204, Floor = 2, RoomTypeId = 3, IsActive = true },
                new Room { Id = 11, Number = 205, Floor = 2, RoomTypeId = 3, IsActive = true },
                new Room { Id = 12, Number = 302, Floor = 3, RoomTypeId = 4, IsActive = true }
            );

            modelBuilder.Entity<Guest>().HasData(
                new Guest { Id = 1, Name = "Kovács Anna", Email = "kovacs.anna@example.com", PhoneNumber = "+36 30 123 4567", RegisteredAt = new DateOnly(2026, 3, 2) },
                new Guest { Id = 2, Name = "Nagy Péter", Email = "nagy.peter@example.com", PhoneNumber = "+36 20 234 5678", RegisteredAt = new DateOnly(2026, 5, 18) },
                new Guest { Id = 3, Name = "Szabó Eszter", Email = "szabo.eszter@example.com", RegisteredAt = new DateOnly(2026, 7, 9) },
                new Guest { Id = 4, Name = "Tóth Gábor", Email = "toth.gabor@example.com", PhoneNumber = "+36 70 345 6789", RegisteredAt = new DateOnly(2026, 9, 21) },
                new Guest { Id = 5, Name = "Horváth Júlia", Email = "horvath.julia@example.com", RegisteredAt = new DateOnly(2026, 11, 3) },
                new Guest { Id = 10, Name = "Molnár Réka", Email = "reka.molnar@example.com", RegisteredAt = new DateOnly(2026, 7, 10) },
                new Guest { Id = 11, Name = "Farkas Dániel", Email = "daniel.farkas@example.com", RegisteredAt = new DateOnly(2026, 7, 15) },
                new Guest { Id = 12, Name = "Varga Lilla", Email = "lilla.varga@example.com", RegisteredAt = new DateOnly(2026, 7, 25) }
            );

            modelBuilder.Entity<Booking>().HasData(
                new Booking { Id = 1, GuestId = 1, RoomId = 1, NumberOfGuests = 1, CheckInDate = new DateOnly(2026, 10, 1), CheckOutDate = new DateOnly(2026, 10, 4), Status = BookingStatus.CheckedOut, TotalPrice = 36000, CreatedAt = new DateOnly(2026, 9, 15) },
                new Booking { Id = 2, GuestId = 2, RoomId = 3, NumberOfGuests = 2, CheckInDate = new DateOnly(2026, 10, 10), CheckOutDate = new DateOnly(2026, 10, 12), Status = BookingStatus.CheckedOut, TotalPrice = 36000, CreatedAt = new DateOnly(2026, 9, 28) },
                new Booking { Id = 3, GuestId = 3, RoomId = 6, NumberOfGuests = 4, CheckInDate = new DateOnly(2026, 11, 5), CheckOutDate = new DateOnly(2026, 11, 9), Status = BookingStatus.CheckedOut, TotalPrice = 112000, CreatedAt = new DateOnly(2026, 10, 20) },
                new Booking { Id = 4, GuestId = 1, RoomId = 5, NumberOfGuests = 2, CheckInDate = new DateOnly(2026, 11, 20), CheckOutDate = new DateOnly(2026, 11, 23), Status = BookingStatus.CheckedOut, TotalPrice = 54000, CreatedAt = new DateOnly(2026, 11, 2) },
                new Booking { Id = 5, GuestId = 4, RoomId = 8, NumberOfGuests = 5, CheckInDate = new DateOnly(2026, 12, 12), CheckOutDate = new DateOnly(2026, 12, 16), Status = BookingStatus.CheckedIn, TotalPrice = 140000, CreatedAt = new DateOnly(2026, 11, 25) },
                new Booking { Id = 6, GuestId = 5, RoomId = 2, NumberOfGuests = 1, CheckInDate = new DateOnly(2026, 12, 13), CheckOutDate = new DateOnly(2026, 12, 15), Status = BookingStatus.CheckedIn, TotalPrice = 24000, CreatedAt = new DateOnly(2026, 12, 1) },
                new Booking { Id = 7, GuestId = 2, RoomId = 7, NumberOfGuests = 3, CheckInDate = new DateOnly(2026, 12, 20), CheckOutDate = new DateOnly(2026, 12, 27), Status = BookingStatus.Confirmed, TotalPrice = 196000, CreatedAt = new DateOnly(2026, 11, 30) },
                new Booking { Id = 8, GuestId = 3, RoomId = 3, NumberOfGuests = 2, CheckInDate = new DateOnly(2026, 12, 24), CheckOutDate = new DateOnly(2026, 12, 26), Status = BookingStatus.Confirmed, TotalPrice = 36000, CreatedAt = new DateOnly(2026, 12, 5) },
                new Booking { Id = 9, GuestId = 4, RoomId = 1, NumberOfGuests = 1, CheckInDate = new DateOnly(2027, 1, 5), CheckOutDate = new DateOnly(2027, 1, 8), Status = BookingStatus.Pending, TotalPrice = 36000, CreatedAt = new DateOnly(2026, 12, 10) },
                new Booking { Id = 10, GuestId = 5, RoomId = 6, NumberOfGuests = 3, CheckInDate = new DateOnly(2026, 12, 28), CheckOutDate = new DateOnly(2027, 1, 2), Status = BookingStatus.Cancelled, TotalPrice = 140000, CreatedAt = new DateOnly(2026, 12, 2) },
                new Booking { Id = 20, GuestId = 10, RoomId = 1, NumberOfGuests = 1, CheckInDate = new DateOnly(2026, 8, 2), CheckOutDate = new DateOnly(2026, 8, 5), Status = BookingStatus.CheckedOut, TotalPrice = 36000, CreatedAt = new DateOnly(2026, 7, 20) },
                new Booking { Id = 21, GuestId = 11, RoomId = 3, NumberOfGuests = 2, CheckInDate = new DateOnly(2026, 8, 12), CheckOutDate = new DateOnly(2026, 8, 15), Status = BookingStatus.CheckedOut, TotalPrice = 54000, CreatedAt = new DateOnly(2026, 7, 25) },
                new Booking { Id = 22, GuestId = 12, RoomId = 6, NumberOfGuests = 3, CheckInDate = new DateOnly(2026, 9, 1), CheckOutDate = new DateOnly(2026, 9, 5), Status = BookingStatus.CheckedOut, TotalPrice = 112000, CreatedAt = new DateOnly(2026, 8, 10) }
            );

            modelBuilder.Entity<Review>().HasData(
                new Review { Id = 1, BookingId = 1, Rating = 5, Comment = "Csendes, tiszta szoba, nagyon kedves személyzet.", CreatedAt = new DateOnly(2026, 10, 5) },
                new Review { Id = 2, BookingId = 2, Rating = 4, Comment = "Jó elhelyezkedés, a reggeli lehetne változatosabb.", CreatedAt = new DateOnly(2026, 10, 13) },
                new Review { Id = 3, BookingId = 3, Rating = 3, CreatedAt = new DateOnly(2026, 11, 10) },
                new Review { Id = 4, BookingId = 20, Rating = 5, Comment = "Nagyon nyugodt volt a pihenés, a szoba tiszta és kényelmes.", CreatedAt = new DateOnly(2026, 8, 6) },
                new Review { Id = 5, BookingId = 21, Rating = 4, Comment = "Kedves fogadtatás és kellemes környezet, szívesen visszatérünk.", CreatedAt = new DateOnly(2026, 8, 16) },
                new Review { Id = 6, BookingId = 22, Rating = 5, Comment = "Tágas szoba, csendes környék, remek hétvége volt.", CreatedAt = new DateOnly(2026, 9, 6) }
            );
        }
    }
}
