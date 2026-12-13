using System.ComponentModel.DataAnnotations;

namespace ItemsService.DTOs;

public class CreateItemDto
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = "";

    [Required, MaxLength(100)]
    public string Brand { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Description { get; set; } = "";

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Price { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }
}

public class UpdateItemDto : CreateItemDto
{
}

public class ItemResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}
