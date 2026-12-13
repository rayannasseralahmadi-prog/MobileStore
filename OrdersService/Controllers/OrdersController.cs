using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.DTOs;
using OrdersService.Models;
using OrdersService.Services;

namespace OrdersService.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Admin,Customer")]
public class OrdersController : ControllerBase
{
    private readonly OrdersDbContext _context;
    private readonly ItemsClient _items;

    private static readonly SemaphoreSlim BuyLock = new(1, 1);

    public OrdersController(
        OrdersDbContext context,
        ItemsClient items)
    {
        _context = context;
        _items = items;
    }

    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private bool IsAdmin => User.IsInRole("Admin");

    private IQueryable<Order> AccessibleOrders()
    {
        return IsAdmin
            ? _context.Orders
            : _context.Orders.Where(o => o.UserId == CurrentUserId);
    }

    private static OrderResponseDto ToDto(Order order)
    {
        return new OrderResponseDto
        {
            Id = order.Id,
            UserId = order.UserId,
            ItemId = order.ItemId,
            ItemName = order.ItemName,
            Quantity = order.Quantity,
            UnitPrice = order.UnitPrice,
            TotalPrice = order.TotalPrice,
            Status = order.Status,
            CreatedAt = order.CreatedAt
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orders = await AccessibleOrders()
            .AsNoTracking()
            .ToListAsync();

        return Ok(orders.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await AccessibleOrders()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        return Ok(ToDto(order));
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(CreateOrderDto dto)
    {
        ItemDetailsDto? item;

        try
        {
            item = await _items.GetItemAsync(dto.ItemId);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or TaskCanceledException
            or System.Text.Json.JsonException)
        {
            return StatusCode(503, new
            {
                message = "Items Service unavailable."
            });
        }

        if (item == null)
            return NotFound(new { message = "Item not found." });

        if (item.StockQuantity < dto.Quantity)
            return Conflict(new { message = "Insufficient stock." });

        var order = new Order
        {
            UserId = CurrentUserId,
            ItemId = item.Id,
            ItemName = item.Name,
            Quantity = dto.Quantity,
            UnitPrice = item.Price,
            TotalPrice = item.Price * dto.Quantity,
            Status = "Pending"
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            ToDto(order));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, UpdateOrderDto dto)
    {
        var order = await AccessibleOrders()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        if (order.Status != "Pending")
            return Conflict(new
            {
                message = "Only pending orders can be updated."
            });

        ItemDetailsDto? item;

        try
        {
            item = await _items.GetItemAsync(order.ItemId);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or TaskCanceledException
            or System.Text.Json.JsonException)
        {
            return StatusCode(503, new
            {
                message = "Items Service unavailable."
            });
        }

        if (item == null)
            return NotFound(new { message = "Item not found." });

        if (item.StockQuantity < dto.Quantity)
            return Conflict(new { message = "Insufficient stock." });

        var total = item.Price * dto.Quantity;

        var affected = await AccessibleOrders()
            .Where(o => o.Id == id && o.Status == "Pending")
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Quantity, dto.Quantity)
                .SetProperty(o => o.UnitPrice, item.Price)
                .SetProperty(o => o.TotalPrice, total)
                .SetProperty(o => o.ItemName, item.Name));

        if (affected == 0)
            return Conflict(new
            {
                message = "Order status changed."
            });

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await AccessibleOrders()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        var affected = await AccessibleOrders()
            .Where(o => o.Id == id &&
                (o.Status == "Pending" || o.Status == "Rejected"))
            .ExecuteDeleteAsync();

        if (affected == 0)
            return Conflict(new
            {
                message = "Purchased or processing orders cannot be deleted."
            });

        return NoContent();
    }

    [HttpPost("{id:int}/buy")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Buy(int id)
    {
        await BuyLock.WaitAsync();

        try
        {
            var order = await AccessibleOrders()
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            if (order.Status == "Purchased")
                return Ok(ToDto(order));

            if (order.Status == "Rejected")
                return Conflict(new
                {
                    message = "Create a new order."
                });

            if (order.Status == "Pending")
            {
                var affected = await AccessibleOrders()
                    .Where(o => o.Id == id && o.Status == "Pending")
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(o => o.Status, "Processing"));

                if (affected == 0)
                    return Conflict(new
                    {
                        message = "Order status changed."
                    });
            }

            order = await AccessibleOrders()
                .AsNoTracking()
                .FirstAsync(o => o.Id == id);

            HttpStatusCode result;

            try
            {
                result = await _items.PurchaseAsync(order);
            }
            catch (Exception ex) when (
                ex is HttpRequestException or TaskCanceledException)
            {
                return StatusCode(503, new
                {
                    message = "Purchase uncertain. Retry the same order."
                });
            }

            if (result == HttpStatusCode.Conflict ||
                result == HttpStatusCode.NotFound)
            {
                await _context.Orders
                    .Where(o => o.Id == id)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(o => o.Status, "Rejected"));

                return Conflict(new
                {
                    message = "Product unavailable, price changed, or insufficient stock."
                });
            }

            if (result != HttpStatusCode.OK)
                return StatusCode(503, new
                {
                    message = "Purchase not confirmed. Retry the same order."
                });

            await _context.Orders
                .Where(o => o.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.Status, "Purchased"));

            order.Status = "Purchased";

            return Ok(ToDto(order));
        }
        finally
        {
            BuyLock.Release();
        }
    }
}
