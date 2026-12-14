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
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]")]
    public class GuestsController : ControllerBase
    {
        private readonly panzioDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public GuestsController(panzioDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResultDto<GuestDto>>> GetAll([FromQuery] PagingQueryDto query)
        {
            var guests = _context.Guests.Select(guest => new GuestDto
            {
                Id = guest.Id,
                Name = guest.Name,
                Email = guest.Email,
                PhoneNumber = guest.PhoneNumber,
                RegisteredAt = guest.RegisteredAt
            });

            guests = (query.SortBy?.ToLowerInvariant()) switch
            {
                "name" => query.SortDescending ? guests.OrderByDescending(guest => guest.Name) : guests.OrderBy(guest => guest.Name),
                "email" => query.SortDescending ? guests.OrderByDescending(guest => guest.Email) : guests.OrderBy(guest => guest.Email),
                "registeredat" => query.SortDescending ? guests.OrderByDescending(guest => guest.RegisteredAt) : guests.OrderBy(guest => guest.RegisteredAt),
                _ => query.SortDescending ? guests.OrderByDescending(guest => guest.Id) : guests.OrderBy(guest => guest.Id)
            };

            var totalCount = await guests.CountAsync();
            var items = await guests
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            return Ok(new PagedResultDto<GuestDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<GuestDto>> GetById(int id)
        {
            var guest = await _context.Guests
                .Where(guest => guest.Id == id)
                .Select(guest => new GuestDto
                {
                    Id = guest.Id,
                    Name = guest.Name,
                    Email = guest.Email,
                    PhoneNumber = guest.PhoneNumber,
                    RegisteredAt = guest.RegisteredAt
                })
                .FirstOrDefaultAsync();

            return guest == null ? NotFound("Nincs ilyen vendég!") : Ok(guest);
        }

        [HttpPost]
        public async Task<ActionResult<GuestDto>> Create(CreateGuestDto dto)
        {
            if (await _context.Guests.AnyAsync(guest => guest.Email == dto.Email))
                return Conflict("Ezzel az e-mail címmel már regisztráltak!");

            var guest = new Guest
            {
                Name = dto.Name,
                Email = dto.Email,
                PhoneNumber = dto.PhoneNumber,
                RegisteredAt = DateOnly.FromDateTime(DateTime.Today)
            };

            _context.Guests.Add(guest);
            await _context.SaveChangesAsync();

            var result = new GuestDto
            {
                Id = guest.Id,
                Name = guest.Name,
                Email = guest.Email,
                PhoneNumber = guest.PhoneNumber,
                RegisteredAt = guest.RegisteredAt
            };

            return CreatedAtAction(nameof(GetById), new { id = guest.Id }, result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateGuestDto dto)
        {
            var guest = await _context.Guests.FindAsync(id);
            if (guest == null)
                return NotFound("Nincs ilyen vendég!");

            if (await _context.Guests.AnyAsync(existing => existing.Email == dto.Email && existing.Id != id))
                return Conflict("Ezzel az e-mail címmel már regisztráltak!");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            if (guest.UserId.HasValue)
            {
                var user = await _userManager.FindByIdAsync(guest.UserId.Value.ToString());
                if (user is null)
                    return Conflict("A vendéghez tartozó felhasználói fiók nem található.");

                var emailResult = await _userManager.SetEmailAsync(user, dto.Email);
                if (!emailResult.Succeeded)
                    return BadRequest(ToValidationProblem(emailResult));

                var userNameResult = await _userManager.SetUserNameAsync(user, dto.Email);
                if (!userNameResult.Succeeded)
                    return BadRequest(ToValidationProblem(userNameResult));

                var phoneResult = await _userManager.SetPhoneNumberAsync(user, dto.PhoneNumber);
                if (!phoneResult.Succeeded)
                    return BadRequest(ToValidationProblem(phoneResult));
            }

            guest.Name = dto.Name;
            guest.Email = dto.Email;
            guest.PhoneNumber = dto.PhoneNumber;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var guest = await _context.Guests.FindAsync(id);
            if (guest == null)
                return NotFound("Nincs ilyen vendég!");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            if (guest.UserId.HasValue)
            {
                var user = await _userManager.FindByIdAsync(guest.UserId.Value.ToString());
                if (user is null)
                    return Conflict("A vendéghez tartozó felhasználói fiók nem található.");

                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                    return BadRequest(ToValidationProblem(deleteResult));
            }

            _context.Guests.Remove(guest);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return NoContent();
        }

        private static ValidationProblemDetails ToValidationProblem(IdentityResult result)
        {
            return new ValidationProblemDetails(result.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray()))
            {
                Status = StatusCodes.Status400BadRequest
            };
        }
    }
}
