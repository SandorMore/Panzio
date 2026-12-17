using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddCompletedGuestReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Guests",
                columns: new[] { "Id", "Email", "Name", "PhoneNumber", "RegisteredAt", "UserId" },
                values: new object[,]
                {
                    { 10, "reka.molnar@example.com", "Molnár Réka", null, new DateOnly(2026, 7, 10), null },
                    { 11, "daniel.farkas@example.com", "Farkas Dániel", null, new DateOnly(2026, 7, 15), null },
                    { 12, "lilla.varga@example.com", "Varga Lilla", null, new DateOnly(2026, 7, 25), null }
                });

            migrationBuilder.InsertData(
                table: "Bookings",
                columns: new[] { "Id", "CheckInDate", "CheckOutDate", "CreatedAt", "GuestId", "NumberOfGuests", "RoomId", "Status", "TotalPrice" },
                values: new object[,]
                {
                    { 20, new DateOnly(2026, 8, 2), new DateOnly(2026, 8, 5), new DateOnly(2026, 7, 20), 10, 1, 1, "CheckedOut", 36000.0 },
                    { 21, new DateOnly(2026, 8, 12), new DateOnly(2026, 8, 15), new DateOnly(2026, 7, 25), 11, 2, 3, "CheckedOut", 54000.0 },
                    { 22, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 5), new DateOnly(2026, 8, 10), 12, 3, 6, "CheckedOut", 112000.0 }
                });

            migrationBuilder.InsertData(
                table: "Reviews",
                columns: new[] { "Id", "BookingId", "Comment", "CreatedAt", "Rating" },
                values: new object[,]
                {
                    { 4, 20, "Nagyon nyugodt volt a pihenés, a szoba tiszta és kényelmes.", new DateOnly(2026, 8, 6), 5 },
                    { 5, 21, "Kedves fogadtatás és kellemes környezet, szívesen visszatérünk.", new DateOnly(2026, 8, 16), 4 },
                    { 6, 22, "Tágas szoba, csendes környék, remek hétvége volt.", new DateOnly(2026, 9, 6), 5 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Reviews",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Bookings",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Guests",
                keyColumn: "Id",
                keyValue: 12);
        }
    }
}
