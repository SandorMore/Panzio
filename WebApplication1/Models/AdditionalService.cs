using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

public sealed class AdditionalService
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public double Price { get; set; }
}
