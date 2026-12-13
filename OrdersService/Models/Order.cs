namespace OrdersService.Models;

public class Order
{
    public int Id { get; set; }
    public string PurchaseKey { get; set; } = Guid.NewGuid().ToString("N");
    public int UserId { get; set; }
    public int ItemId { get; set; }
    public string ItemName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
