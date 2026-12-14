using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class CreateReviewDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Kötelező!")]
        public int BookingId { get; set; }

        [Range(1, 5, ErrorMessage = "1 és 5 között kell lennie!")]
        public int Rating { get; set; }

        [MaxLength(1000, ErrorMessage = "Legfeljebb 1000 karakter lehet!")]
        public string? Comment { get; set; }
    }
}
