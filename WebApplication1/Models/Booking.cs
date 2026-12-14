namespace WebApplication1.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int GuestId { get; set; }
        public Guest Guest { get; set; } = null!;
        public int RoomId { get; set; }
        public Room Room { get; set; } = null!;
        public int NumberOfGuests { get; set; }
        public DateOnly CheckInDate { get; set; }
        public DateOnly CheckOutDate { get; set; }
        public double TotalPrice { get; set; }
        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.Now);
        public Review? Review { get; set; }
    }
}
