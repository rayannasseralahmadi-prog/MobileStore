using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ItemsService.Data;
using ItemsService.DTOs;
using ItemsService.Models;

namespace ItemsService.Controllers;

[ApiController]
[Route("api/items")]
public class ItemsController : ControllerBase
{
    private readonly ItemsDbContext _context;

    public ItemsController(ItemsDbContext context)
    {
        _context = context;
    }

    private static ItemResponseDto ToDto(Item item)
    {
        return new ItemResponseDto
        {
            Id = item.Id,
            Name = item.Name,
            Brand = item.Brand,
            Description = item.Description,
            Price = item.Price,
            StockQuantity = item.StockQuantity,
            ImageUrl = item.ImageUrl,
            CreatedAt = item.CreatedAt
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await _context.Items
            .AsNoTracking()
            .ToListAsync();

        return Ok(items.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _context.Items.FindAsync(id);

        if (item == null)
            return NotFound(new { message = "Item not found." });

        return Ok(ToDto(item));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CreateItemDto dto)
    {
        var item = new Item
        {
            Name = dto.Name.Trim(),
            Brand = dto.Brand.Trim(),
            Description = dto.Description.Trim(),
            Price = dto.Price,
            StockQuantity = dto.StockQuantity
        };

        _context.Items.Add(item);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = item.Id },
            ToDto(item));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        int id, UpdateItemDto dto)
    {
        var item = await _context.Items.FindAsync(id);

        if (item == null)
            return NotFound(new { message = "Item not found." });

        item.Name = dto.Name.Trim();
        item.Brand = dto.Brand.Trim();
        item.Description = dto.Description.Trim();
        item.Price = dto.Price;
        item.StockQuantity = dto.StockQuantity;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Items.FindAsync(id);

        if (item == null)
            return NotFound(new { message = "Item not found." });

        _context.Items.Remove(item);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id:int}/image")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        int id, IFormFile file)
    {
        var item = await _context.Items.FindAsync(id);

        if (item == null)
            return NotFound(new { message = "Item not found." });

        if (file == null || file.Length < 8)
            return BadRequest(new { message = "Invalid image." });

        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new
            {
                message = "Maximum image size is 5 MB."
            });

        var header = new byte[8];

        using (var input = file.OpenReadStream())
        {
            await input.ReadExactlyAsync(header);
        }

        bool isPng = header.SequenceEqual(
            new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        bool isJpeg = header[0] == 255
            && header[1] == 216
            && header[2] == 255;

        if (!isPng && !isJpeg)
            return BadRequest(new
            {
                message = "Only JPG and PNG images are allowed."
            });

        var extension = isPng ? ".png" : ".jpg";

        var folder = "/data/images";
        Directory.CreateDirectory(folder);

        var fileName = Guid.NewGuid().ToString("N") + extension;
        var filePath = Path.Combine(folder, fileName);

        await using (var stream = System.IO.File.Create(filePath))
        {
            await file.CopyToAsync(stream);
        }

        item.ImageUrl = "/images/" + fileName;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Image uploaded successfully.",
            item.Id,
            item.ImageUrl
        });
    }
}
