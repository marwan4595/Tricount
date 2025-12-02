using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.Entities;

namespace TricountApp.Controllers;

[Route("rpc")]
[ApiController]
[Authorize]
public class UserController : ControllerBase
{
    private readonly TricountContext _db;
    private readonly IMapper _mapper;

    public UserController(TricountContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    [HttpGet("get_user_data")]
    public async Task<IActionResult> GetUserData()
    {
        //s'assurer qu il y a un user connecter
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
            return Unauthorized();
        var userId = int.Parse(userIdStr);

        var u = await _db.Users.FindAsync(userId);

        if (u is null)
            return NotFound();

        var dto = _mapper.Map<UserDto>(u);

        return Ok(dto);
    }

    // DTO pour le body JSON
    public record CheckEmailReq(string email, int user_id = 0);

    // - user_id = 0 pour un nouvel utilisateur
    // - user_id > 0 pour autoriser l email actuel lors d une modification
    [HttpPost("check_email_available")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckEmailAvailable([FromBody] CheckEmailReq body)
    {
        if (string.IsNullOrWhiteSpace(body.email))
            return BadRequest(new { error = "email is required" });

        var norm = body.email.Trim();

        var exists = await _db
            .Users.AsNoTracking()
            .AnyAsync(u =>
                // egalite insensible à la casse
                EF.Functions.ILike(u.Email, norm)
                // si user_id > 0, ignore cet utilisateur (cas 'update')
                && (body.user_id == 0 || u.Id != body.user_id)
            );

        return Ok(!exists);
    }

    //[Authorize(Roles = Roles.Admin)]
    [HttpGet("get_all_users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Name).ToListAsync();
        var dto = _mapper.Map<List<UserDto>>(users);

        return Ok(dto);
    }

    public record CheckFullNameReq(string full_name, int user_id = 0);

    // - user_id = 0 pour un nouvel utilisateur
    // - user_id > 0 pour autoriser l name actuel lors d une modification
    [HttpPost("check_full_name_available")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckFullNameAvailable([FromBody] CheckFullNameReq body)
    {
        if (string.IsNullOrWhiteSpace(body.full_name))
            return BadRequest(new { error = "name is required" });

        var norm = body.full_name.Trim();

        var exists = await _db
            .Users.AsNoTracking()
            .AnyAsync(u =>
                // egalite insensible à la casse
                EF.Functions.ILike(u.Name, norm)
                // si user_id > 0, ignore cet utilisateur (cas 'update')
                && (body.user_id == 0 || u.Id != body.user_id)
            );

        return Ok(!exists);
    }
}
