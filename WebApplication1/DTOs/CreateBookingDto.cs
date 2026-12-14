using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class CreateBookingDto : IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "Kötelező!")]
        public int GuestId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Kötelező!")]
        public int RoomId { get; set; }

        [Range(1, 10, ErrorMessage = "1 és 10 között kell lennie!")]
        public int NumberOfGuests { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly? CheckInDate { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly? CheckOutDate { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CheckInDate.HasValue && CheckOutDate.HasValue && CheckOutDate <= CheckInDate)
            {
                yield return new ValidationResult("A távozás napja az érkezés napjánál későbbi kell legyen!", new[] { nameof(CheckOutDate) });
            }
        }
    }
}
