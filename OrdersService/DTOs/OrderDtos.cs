using System.ComponentModel.DataAnnotations;

namespace OrdersService.DTOs;

public class CreateOrderDto
{
    [Range(1, int.MaxValue)]
    public int ItemId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }
}

public class UpdateOrderDto
{
    [Range(1, 100)]
    public int Quantity { get; set; }
}

public class ItemDetailsDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}

public class OrderResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ItemId { get; set; }
    public string ItemName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
