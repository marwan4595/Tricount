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
}
