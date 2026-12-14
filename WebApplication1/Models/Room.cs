using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public int Number { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public int Floor { get; set; }
        [Required(ErrorMessage = "Kötelező!")]
        public int RoomTypeId { get; set; }
        public RoomType RoomType { get; set; } = null!;

        [Required(ErrorMessage = "Kötelező!")]
        public bool IsActive { get; set; } = true;

        public List<Booking> Bookings { get; set; } = new();
    }
}
