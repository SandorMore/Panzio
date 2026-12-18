using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Guest
    {
        public int Id { get; set; }


        [Required(ErrorMessage = "Kötelező!"), MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kötelező!"), EmailAddress]
        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly RegisteredAt { get; set; }

        public int? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        public List<Booking> Bookings { get; set; } = new();
    }
}
