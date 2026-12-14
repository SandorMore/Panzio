using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.DTOs
{
    public class UpdateBookingStatusDto
    {
        [Required(ErrorMessage = "Kötelező!"), EnumDataType(typeof(BookingStatus), ErrorMessage = "Érvénytelen állapot!")]
        public BookingStatus? Status { get; set; }
    }
}
