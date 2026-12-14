using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class SeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Guests",
                columns: new[] { "Id", "Email", "Name", "PhoneNumber", "RegisteredAt" },
                values: new object[,]
                {
                    { 1, "kovacs.anna@example.com", "Kovács Anna", "+36 30 123 4567", new DateOnly(2026, 3, 2) },
                    { 2, "nagy.peter@example.com", "Nagy Péter", "+36 20 234 5678", new DateOnly(2026, 5, 18) },
                    { 3, "szabo.eszter@example.com", "Szabó Eszter", null, new DateOnly(2026, 7, 9) },
                    { 4, "toth.gabor@example.com", "Tóth Gábor", "+36 70 345 6789", new DateOnly(2026, 9, 21) },
                    { 5, "horvath.julia@example.com", "Horváth Júlia", null, new DateOnly(2026, 11, 3) }
                });

            migrationBuilder.InsertData(
                table: "RoomTypes",
                columns: new[] { "Id", "Capacity", "Description", "Name", "PricePerNight" },
                values: new object[,]
                {
                    { 1, 1, "Kis szoba egy fő részére, saját fürdőszobával.", "Egyágyas", 12000.0 },
                    { 2, 2, "Franciaágyas vagy két külön ágyas szoba.", "Kétágyas", 18000.0 },
                    { 3, 4, "Tágas szoba franciaággyal és két egyszemélyes ággyal.", "Családi", 28000.0 },
                    { 4, 5, null, "Apartman", 35000.0 }
                });

            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "Floor", "IsActive", "Number", "RoomTypeId" },
                values: new object[,]
                {
                    { 1, 1, true, 101, 1 },
                    { 2, 1, true, 102, 1 },
                    { 3, 1, true, 103, 2 },
                    { 4, 1, false, 104, 2 },
                    { 5, 2, true, 201, 2 },
                    { 6, 2, true, 202, 3 },
                    { 7, 2, true, 203, 3 },
                    { 8, 3, true, 301, 4 }
                });

            migrationBuilder.InsertData(
                table: "Bookings",
                columns: new[] { "Id", "CheckInDate", "CheckOutDate", "CreatedAt", "GuestId", "NumberOfGuests", "RoomId", "Status", "TotalPrice" },
                values: new object[,]
                {
                    { 1, new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 4), new DateOnly(2026, 9, 15), 1, 1, 1, "CheckedOut", 36000.0 },
                    { 2, new DateOnly(2026, 10, 10), new DateOnly(2026, 10, 12), new DateOnly(2026, 9, 28), 2, 2, 3, "CheckedOut", 36000.0 },
                    { 3, new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 9), new DateOnly(2026, 10, 20), 3, 4, 6, "CheckedOut", 112000.0 },
                    { 4, new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 2), 1, 2, 5, "CheckedOut", 54000.0 },
                    { 5, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 16), new DateOnly(2026, 11, 25), 4, 5, 8, "CheckedIn", 140000.0 },
                    { 6, new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 1), 5, 1, 2, "CheckedIn", 24000.0 },
                    { 7, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 27), new DateOnly(2026, 11, 30), 2, 3, 7, "Confirmed", 196000.0 },
                    { 8, new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), new DateOnly(2026, 12, 5), 3, 2, 3, "Confirmed", 36000.0 }
                });

            migrationBuilder.InsertData(
                table: "Bookings",
                columns: new[] { "Id", "CheckInDate", "CheckOutDate", "CreatedAt", "GuestId", "NumberOfGuests", "RoomId", "TotalPrice" },
                values: new object[] { 9, new DateOnly(2027, 1, 5), new DateOnly(2027, 1, 8), new DateOnly(2026, 12, 10), 4, 1, 1, 36000.0 });

            migrationBuilder.InsertData(
                table: "Bookings",
                columns: new[] { "Id", "CheckInDate", "CheckOutDate", "CreatedAt", "GuestId", "NumberOfGuests", "RoomId", "Status", "TotalPrice" },
                values: new object[] { 10, new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 2), new DateOnly(2026, 12, 2), 5, 3, 6, "Cancelled", 140000.0 });

            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "BookingId", "Comment", "CreatedAt", "Rating" },
                values: new object[,]
                {
                    { 1, 1, "Csendes, tiszta szoba, nagyon kedves személyzet.", new DateOnly(2026, 10, 5), 5 },
                    { 2, 2, "Jó elhelyezkedés, a reggeli lehetne változatosabb.", new DateOnly(2026, 10, 13), 4 },
                    { 3, 3, null, new DateOnly(2026, 11, 10), 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "RoomTypes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Rooms",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "RoomTypes",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "RoomTypes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "RoomTypes",
                keyColumn: "Id",
                keyValue: 3);
        }
    }
}
