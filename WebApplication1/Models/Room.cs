namespace WebApplication1.Models
{
    public class Room
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public int Floor { get; set; }
        public RoomType RoomType { get; set; } = new RoomType();
        public bool IsActive { get; set; } = true;
    }
}
