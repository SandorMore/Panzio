using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class CreateRoomTypeDto
    {
        [Required(ErrorMessage = "Kötelező!"), MaxLength(50, ErrorMessage = "Legfeljebb 50 karakter lehet!")]
        public string Name { get; set; } = string.Empty;

        [Range(1, 10, ErrorMessage = "1 és 10 között kell lennie!")]
        public int Capacity { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "Pozitív számnak kell lennie!")]
        public double PricePerNight { get; set; }

        [MaxLength(1000, ErrorMessage = "Legfeljebb 1000 karakter lehet!")]
        public string? Description { get; set; }
    }
}
