using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomTypesController : ControllerBase
    {
        private static readonly Expression<Func<RoomType, RoomTypeDto>> ToDto = rt => new RoomTypeDto
        {
            Id = rt.Id,
            Name = rt.Name,
            Capacity = rt.Capacity,
            PricePerNight = rt.PricePerNight,
            Description = rt.Description
        };

        private static readonly Func<RoomType, RoomTypeDto> MapToDto = ToDto.Compile();

        private readonly panzioDbContext _context;

        public RoomTypesController(panzioDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<RoomTypeDto>>> GetAll()
        {
            var roomTypes = await _context.RoomTypes
                .OrderBy(rt => rt.Id)
                .Select(ToDto)
                .ToListAsync();

            return Ok(roomTypes);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<RoomTypeDto>> GetById(int id)
        {
            var roomType = await _context.RoomTypes
                .Where(rt => rt.Id == id)
                .Select(ToDto)
                .FirstOrDefaultAsync();

            if (roomType == null)
                return NotFound("Nincs ilyen szobatípus!");

            return Ok(roomType);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<RoomTypeDto>> Create(CreateRoomTypeDto dto)
        {
            if (await _context.RoomTypes.AnyAsync(rt => rt.Name == dto.Name))
                return Conflict("Ilyen nevű szobatípus már létezik!");

            var roomType = new RoomType
            {
                Name = dto.Name,
                Capacity = dto.Capacity,
                PricePerNight = dto.PricePerNight,
                Description = dto.Description
            };

            _context.RoomTypes.Add(roomType);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = roomType.Id }, MapToDto(roomType));
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, UpdateRoomTypeDto dto)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);
            if (roomType == null)
                return NotFound("Nincs ilyen szobatípus!");

            if (await _context.RoomTypes.AnyAsync(rt => rt.Name == dto.Name && rt.Id != id))
                return Conflict("Ilyen nevű szobatípus már létezik!");

            roomType.Name = dto.Name;
            roomType.Capacity = dto.Capacity;
            roomType.PricePerNight = dto.PricePerNight;
            roomType.Description = dto.Description;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);
            if (roomType == null)
                return NotFound("Nincs ilyen szobatípus!");

            _context.RoomTypes.Remove(roomType);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
