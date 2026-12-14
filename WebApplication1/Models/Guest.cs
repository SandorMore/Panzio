using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Guest
    {
        public int Id { get; set; }


        [Required(ErrorMessage = "Kötelező!")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kötelező!")]
        public string Email { get; set; } = string.Empty;
        
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly RegisteredAt { get; set; }

        public List<Booking> Bookings { get; set; } = new();
    }
}
