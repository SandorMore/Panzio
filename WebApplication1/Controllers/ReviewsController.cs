using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly panzioDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewsController(panzioDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<ReviewDto>>> GetAll()
        {
            var reviews = await ProjectReviews(_context.Reviews)
                .OrderByDescending(review => review.CreatedAt)
                .ThenBy(review => review.Id)
                .ToListAsync();

            return Ok(reviews);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<ReviewDto>> GetById(int id)
        {
            var review = await ProjectReviews(_context.Reviews.Where(review => review.Id == id))
                .FirstOrDefaultAsync();

            if (review == null)
                return NotFound("Nincs ilyen értékelés!");

            return Ok(review);
        }

        [HttpPost]
        [Authorize(Roles = "Guest,Admin")]
        public async Task<ActionResult<ReviewDto>> Create(CreateReviewDto dto)
        {
            var booking = await _context.Bookings
                .Include(existing => existing.Guest)
                .Include(existing => existing.Room)
                    .ThenInclude(room => room.RoomType)
                .FirstOrDefaultAsync(existing => existing.Id == dto.BookingId);

            if (booking == null)
                return BadRequest("Nincs ilyen foglalás!");

            if (booking.Status != BookingStatus.CheckedOut)
                return UnprocessableEntity("Értékelést csak lezárult foglalásról lehet írni!");

            if (User.IsInRole("Guest"))
            {
                var user = await _userManager.GetUserAsync(User);
                var guestOwnsBooking = user is not null &&
                    await _context.Guests.AnyAsync(guest =>
                        guest.UserId == user.Id && guest.Id == booking.GuestId);
                if (!guestOwnsBooking)
                    return NotFound("Nincs ilyen foglalás!");
            }

            if (await _context.Reviews.AnyAsync(review => review.BookingId == dto.BookingId))
                return Conflict("Ehhez a foglaláshoz már tartozik értékelés!");

            var review = new Review
            {
                BookingId = dto.BookingId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateOnly.FromDateTime(DateTime.Today)
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            var result = new ReviewDto
            {
                Id = review.Id,
                BookingId = review.BookingId,
                GuestName = booking.Guest.Name,
                RoomNumber = booking.Room.Number,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            };

            return CreatedAtAction(nameof(GetById), new { id = review.Id }, result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var review = await _context.Reviews.FindAsync(new object?[] { id }, cancellationToken);
            if (review is null)
                return NotFound("Nincs ilyen értékelés!");

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync(cancellationToken);
            return NoContent();
        }

        private static IQueryable<ReviewDto> ProjectReviews(IQueryable<Review> reviews)
        {
            return reviews.Select(review => new ReviewDto
            {
                Id = review.Id,
                BookingId = review.BookingId,
                GuestName = review.Booking.Guest.Name,
                RoomNumber = review.Booking.Room.Number,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            });
        }
    }
}
