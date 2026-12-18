using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BookingsController : ControllerBase
    {
        private readonly panzioDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingsController(panzioDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<PagedResultDto<BookingDto>>> GetAll(
            [FromQuery] BookingQueryDto query,
            CancellationToken cancellationToken)
        {
            return await GetPagedBookings(query, null, cancellationToken);
        }

        [HttpGet("mine")]
        [Authorize(Roles = "Guest")]
        public async Task<ActionResult<PagedResultDto<BookingDto>>> GetMine(
            [FromQuery] BookingQueryDto query,
            CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);
            var guestId = user is null
                ? null
                : await _context.Guests
                    .Where(guest => guest.UserId == user.Id)
                    .Select(guest => (int?)guest.Id)
                    .FirstOrDefaultAsync(cancellationToken);
            if (!guestId.HasValue)
                return Forbid();

            return await GetPagedBookings(query, guestId.Value, cancellationToken);
        }

        private async Task<ActionResult<PagedResultDto<BookingDto>>> GetPagedBookings(
            BookingQueryDto query,
            int? ownerGuestId,
            CancellationToken cancellationToken)
        {
            var bookings = _context.Bookings.AsQueryable();

            if (query.From.HasValue)
                bookings = bookings.Where(booking => booking.CheckOutDate > query.From.Value);
            if (query.To.HasValue)
                bookings = bookings.Where(booking => booking.CheckInDate <= query.To.Value);
            if (query.Status.HasValue)
                bookings = bookings.Where(booking => booking.Status == query.Status.Value);
            if (ownerGuestId.HasValue)
                bookings = bookings.Where(booking => booking.GuestId == ownerGuestId.Value);
            else if (query.GuestId.HasValue)
                bookings = bookings.Where(booking => booking.GuestId == query.GuestId.Value);

            var results = bookings.Select(booking => new BookingDto
            {
                Id = booking.Id,
                GuestId = booking.GuestId,
                GuestName = booking.Guest.Name,
                RoomId = booking.RoomId,
                RoomNumber = booking.Room.Number,
                RoomTypeName = booking.Room.RoomType.Name,
                NumberOfGuests = booking.NumberOfGuests,
                CheckInDate = booking.CheckInDate,
                CheckOutDate = booking.CheckOutDate,
                Status = booking.Status,
                TotalPrice = booking.TotalPrice,
                CreatedAt = booking.CreatedAt
            });

            results = (query.SortBy?.ToLowerInvariant()) switch
            {
                "guestname" => query.SortDescending ? results.OrderByDescending(booking => booking.GuestName) : results.OrderBy(booking => booking.GuestName),
                "roomnumber" => query.SortDescending ? results.OrderByDescending(booking => booking.RoomNumber) : results.OrderBy(booking => booking.RoomNumber),
                "checkindate" => query.SortDescending ? results.OrderByDescending(booking => booking.CheckInDate) : results.OrderBy(booking => booking.CheckInDate),
                "checkoutdate" => query.SortDescending ? results.OrderByDescending(booking => booking.CheckOutDate) : results.OrderBy(booking => booking.CheckOutDate),
                "status" => query.SortDescending ? results.OrderByDescending(booking => booking.Status) : results.OrderBy(booking => booking.Status),
                "totalprice" => query.SortDescending ? results.OrderByDescending(booking => booking.TotalPrice) : results.OrderBy(booking => booking.TotalPrice),
                "createdat" => query.SortDescending ? results.OrderByDescending(booking => booking.CreatedAt) : results.OrderBy(booking => booking.CreatedAt),
                _ => query.SortDescending ? results.OrderByDescending(booking => booking.Id) : results.OrderBy(booking => booking.Id)
            };

            var totalCount = await results.CountAsync(cancellationToken);
            var items = await results
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return Ok(new PagedResultDto<BookingDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Guest,Admin")]
        public async Task<ActionResult<BookingDto>> GetById(int id)
        {
            var bookings = _context.Bookings.Where(booking => booking.Id == id);
            if (User.IsInRole("Guest"))
            {
                var user = await _userManager.GetUserAsync(User);
                if (user is null)
                    return NotFound("Nincs ilyen foglalás!");
                bookings = bookings.Where(booking => booking.Guest.UserId == user.Id);
            }

            var booking = await ProjectBookings(bookings)
                .FirstOrDefaultAsync();

            if (booking == null)
                return NotFound("Nincs ilyen foglalás!");

            return Ok(booking);
        }

        [HttpPost]
        [Authorize(Roles = "Guest,Admin")]
        public async Task<ActionResult<BookingDto>> Create(CreateBookingDto dto)
        {
            int guestId;
            if (User.IsInRole("Admin"))
            {
                if (!dto.GuestId.HasValue || dto.GuestId.Value < 1)
                    return BadRequest("Adminisztrátori foglaláshoz vendégazonosító szükséges!");
                guestId = dto.GuestId.Value;
            }
            else
            {
                var user = await _userManager.GetUserAsync(User);
                if (user is null)
                    return Forbid();

                var ownGuestId = await _context.Guests
                    .Where(guest => guest.UserId == user.Id)
                    .Select(guest => (int?)guest.Id)
                    .FirstOrDefaultAsync();
                if (!ownGuestId.HasValue)
                    return Forbid();

                guestId = ownGuestId.Value;
            }

            if (!await _context.Guests.AnyAsync(guest => guest.Id == guestId))
                return BadRequest("Nincs ilyen vendég!");

            var room = await _context.Rooms
                .Include(room => room.RoomType)
                .FirstOrDefaultAsync(room => room.Id == dto.RoomId);

            if (room == null)
                return BadRequest("Nincs ilyen szoba!");

            var checkInDate = dto.CheckInDate!.Value;
            var checkOutDate = dto.CheckOutDate!.Value;
            var validationError = await ValidateRoomForBooking(room, dto.NumberOfGuests, checkInDate, checkOutDate);
            if (validationError != null)
                return validationError;

            var booking = new Booking
            {
                GuestId = guestId,
                RoomId = dto.RoomId,
                NumberOfGuests = dto.NumberOfGuests,
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                Status = BookingStatus.Pending,
                TotalPrice = (checkOutDate.DayNumber - checkInDate.DayNumber) * room.RoomType.PricePerNight,
                CreatedAt = DateOnly.FromDateTime(DateTime.Today)
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var result = await ProjectBookings(_context.Bookings.Where(existing => existing.Id == booking.Id))
                .FirstAsync();
            return CreatedAtAction(nameof(GetById), new { id = booking.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, UpdateBookingDto dto)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound("Nincs ilyen foglalás!");

            var room = await _context.Rooms
                .Include(existing => existing.RoomType)
                .FirstOrDefaultAsync(existing => existing.Id == dto.RoomId);

            if (room == null)
                return BadRequest("Nincs ilyen szoba!");

            var checkInDate = dto.CheckInDate!.Value;
            var checkOutDate = dto.CheckOutDate!.Value;
            var validationError = await ValidateRoomForBooking(room, dto.NumberOfGuests, checkInDate, checkOutDate, booking.Id);
            if (validationError != null)
                return validationError;

            booking.RoomId = dto.RoomId;
            booking.NumberOfGuests = dto.NumberOfGuests;
            booking.CheckInDate = checkInDate;
            booking.CheckOutDate = checkOutDate;
            booking.TotalPrice = (checkOutDate.DayNumber - checkInDate.DayNumber) * room.RoomType.PricePerNight;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Guest,Admin")]
        public async Task<IActionResult> UpdateStatus(int id, UpdateBookingStatusDto dto)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound("Nincs ilyen foglalás!");

            var newStatus = dto.Status!.Value;
            if (User.IsInRole("Guest"))
            {
                var user = await _userManager.GetUserAsync(User);
                var guestOwnsBooking = user is not null &&
                    await _context.Guests.AnyAsync(guest =>
                        guest.UserId == user.Id && guest.Id == booking.GuestId);
                if (!guestOwnsBooking)
                    return NotFound("Nincs ilyen foglalás!");
                if (newStatus != BookingStatus.Cancelled)
                    return Forbid();
            }

            var canTransition = booking.Status switch
            {
                BookingStatus.Pending => newStatus is BookingStatus.Confirmed or BookingStatus.Cancelled,
                BookingStatus.Confirmed => newStatus is BookingStatus.CheckedIn or BookingStatus.Cancelled,
                BookingStatus.CheckedIn => newStatus == BookingStatus.CheckedOut,
                _ => false
            };

            if (!canTransition)
                return UnprocessableEntity("Érvénytelen foglalási állapotváltás!");

            if (newStatus == BookingStatus.Cancelled && DateOnly.FromDateTime(DateTime.Today) >= booking.CheckInDate)
                return UnprocessableEntity("A foglalás csak az érkezés napja előtt mondható le!");

            booking.Status = newStatus;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound("Nincs ilyen foglalás!");

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private async Task<ActionResult?> ValidateRoomForBooking(Room room, int numberOfGuests, DateOnly checkInDate, DateOnly checkOutDate, int? bookingId = null)
        {
            if (!room.IsActive)
                return UnprocessableEntity("Csak aktív szoba foglalható!");

            if (numberOfGuests > room.RoomType.Capacity)
                return UnprocessableEntity("A vendégek száma meghaladja a szoba kapacitását!");

            var overlaps = await _context.Bookings.AnyAsync(booking =>
                booking.RoomId == room.Id &&
                booking.Status != BookingStatus.Cancelled &&
                (!bookingId.HasValue || booking.Id != bookingId.Value) &&
                booking.CheckInDate < checkOutDate &&
                booking.CheckOutDate > checkInDate);

            return overlaps ? Conflict("A szobára ebben az időszakban már van foglalás!") : null;
        }

        private static IQueryable<BookingDto> ProjectBookings(IQueryable<Booking> bookings)
        {
            return bookings.Select(booking => new BookingDto
            {
                Id = booking.Id,
                GuestId = booking.GuestId,
                GuestName = booking.Guest.Name,
                RoomId = booking.RoomId,
                RoomNumber = booking.Room.Number,
                RoomTypeName = booking.Room.RoomType.Name,
                NumberOfGuests = booking.NumberOfGuests,
                CheckInDate = booking.CheckInDate,
                CheckOutDate = booking.CheckOutDate,
                Status = booking.Status,
                TotalPrice = booking.TotalPrice,
                CreatedAt = booking.CreatedAt
            });
        }
    }
}
