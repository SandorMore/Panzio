namespace WebApplication1.DTOs
{
    public class ReviewDto
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public string GuestName { get; set; } = string.Empty;
        public int RoomNumber { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateOnly CreatedAt { get; set; }
    }
}
