using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly panzioDbContext _context;

        public ReportsController(panzioDbContext context)
        {
            _context = context;
        }

        [HttpGet("occupancy")]
        public async Task<ActionResult<List<RoomTypeOccupancyDto>>> GetOccupancy([FromQuery] ReportPeriodQueryDto query)
        {
            var from = query.From!.Value;
            var to = query.To!.Value;
            var periodNights = to.DayNumber - from.DayNumber + 1;

            var roomTypes = await _context.RoomTypes
                .Select(roomType => new
                {
                    roomType.Id,
                    roomType.Name,
                    RoomCount = roomType.Rooms.Count(room => room.IsActive)
                })
                .OrderBy(roomType => roomType.Id)
                .ToListAsync();

            var bookings = await _context.Bookings
                .Where(booking =>
                    booking.Status != BookingStatus.Cancelled &&
                    booking.Room.IsActive &&
                    booking.CheckInDate <= to &&
                    booking.CheckOutDate > from)
                .Select(booking => new
                {
                    booking.Room.RoomTypeId,
                    booking.CheckInDate,
                    booking.CheckOutDate
                })
                .ToListAsync();

            var results = roomTypes.Select(roomType =>
            {
                var bookedNights = bookings
                    .Where(booking => booking.RoomTypeId == roomType.Id)
                    .Sum(booking =>
                    {
                        var start = Math.Max(booking.CheckInDate.DayNumber, from.DayNumber);
                        var end = Math.Min(booking.CheckOutDate.DayNumber, to.DayNumber + 1);
                        return Math.Max(0, end - start);
                    });
                var availableNights = roomType.RoomCount * periodNights;

                return new RoomTypeOccupancyDto
                {
                    RoomTypeId = roomType.Id,
                    RoomTypeName = roomType.Name,
                    RoomCount = roomType.RoomCount,
                    BookedNights = bookedNights,
                    AvailableNights = availableNights,
                    OccupancyRate = availableNights == 0 ? 0 : (double)bookedNights / availableNights
                };
            }).ToList();

            return Ok(results);
        }

        [HttpGet("revenue")]
        public async Task<ActionResult<List<PeriodRevenueDto>>> GetRevenue([FromQuery] ReportPeriodQueryDto query)
        {
            var from = query.From!.Value;
            var to = query.To!.Value;

            var revenue = await _context.Bookings
                .Where(booking =>
                    booking.Status == BookingStatus.CheckedOut &&
                    booking.CheckInDate >= from &&
                    booking.CheckInDate <= to)
                .GroupBy(booking => new { booking.CheckInDate.Year, booking.CheckInDate.Month })
                .Select(group => new PeriodRevenueDto
                {
                    Year = group.Key.Year,
                    Month = group.Key.Month,
                    BookingCount = group.Count(),
                    TotalRevenue = group.Sum(booking => booking.TotalPrice)
                })
                .OrderBy(result => result.Year)
                .ThenBy(result => result.Month)
                .ToListAsync();

            return Ok(revenue);
        }

        [HttpGet("room-ratings")]
        public async Task<ActionResult<List<RoomAverageRatingDto>>> GetRoomRatings()
        {
            var ratings = await _context.Reviews
                .GroupBy(review => new
                {
                    review.Booking.RoomId,
                    review.Booking.Room.Number,
                    RoomTypeName = review.Booking.Room.RoomType.Name
                })
                .Select(group => new RoomAverageRatingDto
                {
                    RoomId = group.Key.RoomId,
                    RoomNumber = group.Key.Number,
                    RoomTypeName = group.Key.RoomTypeName,
                    ReviewCount = group.Count(),
                    AverageRating = group.Average(review => review.Rating)
                })
                .OrderByDescending(result => result.AverageRating)
                .ThenBy(result => result.RoomNumber)
                .ToListAsync();

            return Ok(ratings);
        }

        [HttpGet("top-guests")]
        public async Task<ActionResult<List<TopGuestDto>>> GetTopGuests()
        {
            var guests = await _context.Bookings
                .Where(booking => booking.Status == BookingStatus.CheckedOut)
                .GroupBy(booking => new
                {
                    booking.GuestId,
                    booking.Guest.Name,
                    booking.Guest.Email
                })
                .Select(group => new TopGuestDto
                {
                    GuestId = group.Key.GuestId,
                    Name = group.Key.Name,
                    Email = group.Key.Email,
                    BookingCount = group.Count(),
                    TotalSpent = group.Sum(booking => booking.TotalPrice)
                })
                .OrderByDescending(guest => guest.BookingCount)
                .ThenByDescending(guest => guest.TotalSpent)
                .ThenBy(guest => guest.GuestId)
                .Take(10)
                .ToListAsync();

            return Ok(guests);
        }
    }
}
