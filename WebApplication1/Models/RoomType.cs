using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class RoomType
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kötelező!"), MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kötelező!"), Range(1, 10)]
        public int Capacity { get; set; }

        [Required(ErrorMessage = "Kötelező!"), Range(1, int.MaxValue)]
        public double PricePerNight { get; set; }

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        public List<Room> Rooms { get; set; } = new();
    }
}
