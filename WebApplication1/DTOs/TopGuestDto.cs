namespace WebApplication1.DTOs
{
    public class TopGuestDto
    {
        public int GuestId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int BookingCount { get; set; }
        public double TotalSpent { get; set; }
    }
}
