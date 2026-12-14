namespace WebApplication1.DTOs
{
    public class RoomAverageRatingDto
    {
        public int RoomId { get; set; }
        public int RoomNumber { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
    }
}
