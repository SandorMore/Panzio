namespace WebApplication1.DTOs
{
    public class RoomTypeOccupancyDto
    {
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = string.Empty;
        public int RoomCount { get; set; }
        public int BookedNights { get; set; }
        public int AvailableNights { get; set; }
        public double OccupancyRate { get; set; }
    }
}
