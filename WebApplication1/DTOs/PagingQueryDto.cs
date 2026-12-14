using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs
{
    public class PagingQueryDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Legalább 1 kell legyen!")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "1 és 100 között kell lennie!")]
        public int PageSize { get; set; } = 10;

        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }
    }
}
