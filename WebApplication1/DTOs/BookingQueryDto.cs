using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.DTOs
{
    public class BookingQueryDto : PagingQueryDto, IValidatableObject
    {
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }

        [EnumDataType(typeof(BookingStatus), ErrorMessage = "Érvénytelen állapot!")]
        public BookingStatus? Status { get; set; }

        public int? GuestId { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (From.HasValue && To.HasValue && To < From)
            {
                yield return new ValidationResult("Az időszak vége nem lehet korábbi a kezdeténél!", new[] { nameof(To) });
            }
        }
    }
}
