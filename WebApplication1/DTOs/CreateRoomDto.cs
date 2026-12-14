using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class CreateRoomDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Pozitív számnak kell lennie!")]
        public int Number { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Nem lehet negatív!")]
        public int Floor { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Kötelező!")]
        public int RoomTypeId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
