using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class UpdateGuestDto
    {
        [Required(ErrorMessage = "Kötelező!"), MaxLength(100, ErrorMessage = "Legfeljebb 100 karakter lehet!")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kötelező!"), EmailAddress(ErrorMessage = "Érvénytelen e-mail cím!")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Érvénytelen telefonszám!")]
        public string? PhoneNumber { get; set; }
    }
}
