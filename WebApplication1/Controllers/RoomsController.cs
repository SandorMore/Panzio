using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly panzioDbContext _context;

        public RoomsController(panzioDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<PagedResultDto<RoomDto>>> GetAll([FromQuery] PagingQueryDto query)
        {
            var rooms = _context.Rooms.Select(room => new RoomDto
            {
                Id = room.Id,
                Number = room.Number,
                Floor = room.Floor,
                IsActive = room.IsActive,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = room.RoomType.Name,
                Capacity = room.RoomType.Capacity,
                PricePerNight = room.RoomType.PricePerNight
            });

            rooms = (query.SortBy?.ToLowerInvariant()) switch
            {
                "number" => query.SortDescending ? rooms.OrderByDescending(room => room.Number) : rooms.OrderBy(room => room.Number),
                "floor" => query.SortDescending ? rooms.OrderByDescending(room => room.Floor) : rooms.OrderBy(room => room.Floor),
                "roomtypename" => query.SortDescending ? rooms.OrderByDescending(room => room.RoomTypeName) : rooms.OrderBy(room => room.RoomTypeName),
                "capacity" => query.SortDescending ? rooms.OrderByDescending(room => room.Capacity) : rooms.OrderBy(room => room.Capacity),
                "pricepernight" => query.SortDescending ? rooms.OrderByDescending(room => room.PricePerNight) : rooms.OrderBy(room => room.PricePerNight),
                "isactive" => query.SortDescending ? rooms.OrderByDescending(room => room.IsActive) : rooms.OrderBy(room => room.IsActive),
                _ => query.SortDescending ? rooms.OrderByDescending(room => room.Id) : rooms.OrderBy(room => room.Id)
            };

            var totalCount = await rooms.CountAsync();
            var items = await rooms
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            return Ok(new PagedResultDto<RoomDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = query.Page,
                PageSize = query.PageSize
            });
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<RoomDto>> GetById(int id)
        {
            var room = await _context.Rooms
                .Where(room => room.Id == id)
                .Select(room => new RoomDto
                {
                    Id = room.Id,
                    Number = room.Number,
                    Floor = room.Floor,
                    IsActive = room.IsActive,
                    RoomTypeId = room.RoomTypeId,
                    RoomTypeName = room.RoomType.Name,
                    Capacity = room.RoomType.Capacity,
                    PricePerNight = room.RoomType.PricePerNight
                })
                .FirstOrDefaultAsync();

            return room == null ? NotFound("Nincs ilyen szoba!") : Ok(room);
        }

        [HttpGet("available")]
        [AllowAnonymous]
        public async Task<ActionResult<List<RoomDto>>> GetAvailable([FromQuery] RoomSearchDto query)
        {
            var checkInDate = query.CheckInDate!.Value;
            var checkOutDate = query.CheckOutDate!.Value;

            var rooms = await _context.Rooms
                .Where(room => room.IsActive && room.RoomType.Capacity >= query.NumberOfGuests)
                .Where(room => !_context.Bookings.Any(booking =>
                    booking.RoomId == room.Id &&
                    booking.Status != BookingStatus.Cancelled &&
                    booking.CheckInDate < checkOutDate &&
                    booking.CheckOutDate > checkInDate))
                .OrderBy(room => room.Number)
                .Select(room => new RoomDto
                {
                    Id = room.Id,
                    Number = room.Number,
                    Floor = room.Floor,
                    IsActive = room.IsActive,
                    RoomTypeId = room.RoomTypeId,
                    RoomTypeName = room.RoomType.Name,
                    Capacity = room.RoomType.Capacity,
                    PricePerNight = room.RoomType.PricePerNight
                })
                .ToListAsync();

            return Ok(rooms);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<RoomDto>> Create(CreateRoomDto dto)
        {
            if (await _context.Rooms.AnyAsync(room => room.Number == dto.Number))
                return Conflict("Ilyen számú szoba már létezik!");

            var roomType = await _context.RoomTypes.FindAsync(dto.RoomTypeId);
            if (roomType == null)
                return BadRequest("Nincs ilyen szobatípus!");

            var room = new Room
            {
                Number = dto.Number,
                Floor = dto.Floor,
                RoomTypeId = dto.RoomTypeId,
                IsActive = dto.IsActive
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = room.Id }, new RoomDto
            {
                Id = room.Id,
                Number = room.Number,
                Floor = room.Floor,
                IsActive = room.IsActive,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = roomType.Name,
                Capacity = roomType.Capacity,
                PricePerNight = roomType.PricePerNight
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, UpdateRoomDto dto)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
                return NotFound("Nincs ilyen szoba!");

            if (await _context.Rooms.AnyAsync(existing => existing.Number == dto.Number && existing.Id != id))
                return Conflict("Ilyen számú szoba már létezik!");

            if (!await _context.RoomTypes.AnyAsync(roomType => roomType.Id == dto.RoomTypeId))
                return BadRequest("Nincs ilyen szobatípus!");

            room.Number = dto.Number;
            room.Floor = dto.Floor;
            room.RoomTypeId = dto.RoomTypeId;
            room.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
                return NotFound("Nincs ilyen szoba!");

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
