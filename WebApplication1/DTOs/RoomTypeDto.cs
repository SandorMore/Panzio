namespace WebApplication1.DTOs
{
    public class RoomTypeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public double PricePerNight { get; set; }
        public string? Description { get; set; }
    }
}
