using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class ReportPeriodQueryDto : IValidatableObject
    {
        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly? From { get; set; }

        [Required(ErrorMessage = "Kötelező!")]
        public DateOnly? To { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (From.HasValue && To.HasValue && To < From)
            {
                yield return new ValidationResult("Az időszak vége nem lehet korábbi a kezdeténél!", new[] { nameof(To) });
            }
        }
    }
}
