using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.DTOs;
using UsersService.Models;

namespace UsersService.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly UsersDbContext _context;
    private readonly IPasswordHasher<User> _hasher;

    public UsersController(
        UsersDbContext context,
        IPasswordHasher<User> hasher)
    {
        _context = context;
        _hasher = hasher;
    }

    private static UserResponseDto ToDto(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _context.Users
            .AsNoTracking()
            .ToListAsync();

        return Ok(users.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        return Ok(ToDto(user));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _context.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Email already exists." });

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PhoneNumber = dto.PhoneNumber,
            Role = "Customer"
        };

        user.PasswordHash = _hasher.HashPassword(user, dto.Password);

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is Microsoft.Data.Sqlite.SqliteException
            { SqliteExtendedErrorCode: 2067 })
        {
            return Conflict(new { message = "Email already exists." });
        }

        return CreatedAtAction(
            nameof(GetById),
            new { id = user.Id },
            ToDto(user));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateUserDto dto)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _context.Users.AnyAsync(
            u => u.Email == email && u.Id != id))
            return Conflict(new { message = "Email already exists." });

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        user.PhoneNumber = dto.PhoneNumber;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is Microsoft.Data.Sqlite.SqliteException
            { SqliteExtendedErrorCode: 2067 })
        {
            return Conflict(new { message = "Email already exists." });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFound(new { message = "User not found." });

        if (user.Role == "Admin")
            return BadRequest(new
            {
                message = "Admin accounts cannot be deleted."
            });

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
