using System.ComponentModel.DataAnnotations;

namespace ItemsService.Models;

public class StockPurchase
{
    [Key]
    public string PurchaseKey { get; set; } = "";

    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
