using System.Security.Cryptography;
using System.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ItemsService.Data;
using ItemsService.Models;

namespace ItemsService.Controllers;

public class StockPurchaseDto
{
    [Required]
    public string PurchaseKey { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int ItemId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal ExpectedPrice { get; set; }
}

[ApiController]
[Route("api/internal/stock")]
public class StockController : ControllerBase
{
    private readonly ItemsDbContext _context;
    private readonly IConfiguration _config;

    public StockController(
        ItemsDbContext context,
        IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    [HttpPost("purchase")]
    public async Task<IActionResult> Purchase(
        StockPurchaseDto dto)
    {
        var secret = _config["Stock:Key"];
        var supplied = Request.Headers["X-Internal-Key"].ToString();

        if (string.IsNullOrEmpty(secret) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(supplied)))
        {
            return Unauthorized();
        }

        if (!Guid.TryParse(dto.PurchaseKey, out var purchaseId))
            return BadRequest(new { message = "Invalid purchase key." });

        var key = purchaseId.ToString("N");

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var previous = await _context.StockPurchases
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PurchaseKey == key);

        if (previous != null)
        {
            if (previous.ItemId != dto.ItemId ||
                previous.Quantity != dto.Quantity ||
                previous.UnitPrice != dto.ExpectedPrice)
            {
                return Conflict(new
                {
                    message = "Purchase key already used."
                });
            }

            return Ok(new
            {
                message = "Purchase already processed."
            });
        }

        var item = await _context.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == dto.ItemId);

        if (item == null)
            return NotFound(new { message = "Item not found." });

        if (item.Price != dto.ExpectedPrice)
            return Conflict(new { message = "Item price changed." });

        var affected = await _context.Items
            .Where(i => i.Id == dto.ItemId &&
                        i.StockQuantity >= dto.Quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    i => i.StockQuantity,
                    i => i.StockQuantity - dto.Quantity));

        if (affected == 0)
            return Conflict(new { message = "Insufficient stock." });

        _context.StockPurchases.Add(new StockPurchase
        {
            PurchaseKey = key,
            ItemId = dto.ItemId,
            Quantity = dto.Quantity,
            UnitPrice = item.Price
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return Ok(new
        {
            message = "Stock deducted successfully."
        });
    }
}
