using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int GuestId { get; set; }
        public Guest Guest { get; set; } = null!;
        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int NumberOfGuests { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckOutDate { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [Range(0, double.MaxValue)]
        public double TotalPrice { get; set; }
        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public Review? Review { get; set; }
    }
}
