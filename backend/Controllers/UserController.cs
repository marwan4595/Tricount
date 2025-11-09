using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;

namespace TricountApp.Controllers;

[Route("rpc")]
[ApiController]
[Authorize]
public class UserController : ControllerBase
{
    private readonly TricountContext _db;

    public UserController(TricountContext db) => _db = db;

    [HttpGet("get_user_data")]
    public async Task<IActionResult> GetUserData()
    {
        //s'assurer qu il y a un user connecter
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
            return Unauthorized();
        var userId = int.Parse(userIdStr);

        var u = await _db
            .Users.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new
            {
                id = x.Id,
                email = x.Email,
                full_name = x.Name,
                iban = x.Iban,
                role = x.Role,
            })
            .SingleOrDefaultAsync();

        if (u is null)
            return NotFound();

        return Ok(u);
    }

    // - user_id = 0 pour un nouvel utilisateur
    // - user_id > 0 pour autoriser l email actuel lors d une modification
    [HttpGet("check_email_available")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckEmailAvailable(
        [FromQuery] string email,
        [FromQuery] int user_id = 0
    )
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { error = "email is required" });

        var norm = email.Trim();

        var exists = await _db
            .Users.AsNoTracking()
            .AnyAsync(u =>
                // egalite insensible à la casse
                EF.Functions.ILike(u.Email, norm)
                // si user_id > 0, ignore cet utilisateur (cas 'update')
                && (user_id == 0 || u.Id != user_id)
            );

        return Ok(!exists);
    }

    [HttpGet("get_all_users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var query = await _db
            .Users.Select(u => new
            {
                id = u.Id,
                email = u.Email,
                full_name = u.Name,
                iban = u.Iban,
                role = u.Role,
            })
            .ToListAsync();

        return Ok(query);
    }

    // - user_id = 0 pour un nouvel utilisateur
    // - user_id > 0 pour autoriser l name actuel lors d une modification
    [HttpGet("check_full_name_available")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckFullNameAvailable(
        [FromQuery] string full_name,
        [FromQuery] int user_id = 0
    )
    {
        if (string.IsNullOrWhiteSpace(full_name))
            return BadRequest(new { error = "name is required" });

        var norm = full_name.Trim();

        var exists = await _db
            .Users.AsNoTracking()
            .AnyAsync(u =>
                // egalite insensible à la casse
                EF.Functions.ILike(u.Name, norm)
                // si user_id > 0, ignore cet utilisateur (cas 'update')
                && (user_id == 0 || u.Id != user_id)
            );

        return Ok(!exists);
    }
}
