using WebApplication1.Models;

namespace WebApplication1.DTOs
{
    public class BookingDto
    {
        public int Id { get; set; }
        public int GuestId { get; set; }
        public string GuestName { get; set; } = string.Empty;
        public int RoomId { get; set; }
        public int RoomNumber { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public int NumberOfGuests { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckOutDate { get; set; }
        public BookingStatus Status { get; set; }
        public double TotalPrice { get; set; }
        public DateOnly CreatedAt { get; set; }
    }
}
