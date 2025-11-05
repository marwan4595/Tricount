using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;

namespace TricountApp.Controllers;

[Route("rpc")]
[ApiController]
[Authorize]
public class TricountController(TricountContext context, IMapper mapper) : ControllerBase
{
    // GET: rpc/ping
    [AllowAnonymous]
    [HttpGet("ping")]
    public ActionResult<string> Ping()
    {
        return "\"Hello from project prid-2526-a07!\"";
    }

    // POST: rpc/reset_database
    [AllowAnonymous]
    [HttpPost("reset_database")]
    public async Task<ActionResult> ResetDatabase()
    {
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();
        return NoContent();
    }

    //GET: rpc/get_my_tricounts
    [HttpGet("get_my_tricounts")]
    public async Task<IActionResult> GetMyTricounts() {
        //s'assurer qu il y a un user connecter
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
            return Unauthorized();
        var userId = int.Parse(userIdStr);

        // cherche les tricounts que l'user à cree ou aux il participe, tri par date de derniere operation, sinon date de creation
        var query = context
            .Tricounts.Where(t =>
                t.CreatorId == userId || t.Participants.Any(p => p.UserId == userId)
            )
            .Select(t => new {
                t,
                lastOp = t.Operations.Max(o => (DateTime?)o.CreatedAt) ?? t.CreatedAt,
            })
            .OrderByDescending(x => x.lastOp)
            .Select(x => new {
                id = x.t.Id,
                title = x.t.Title,
                description = x.t.Description,
                created_at = x.t.CreatedAt,
                creator = x.t.CreatorId,
                participants = x
                    .t.Participants.Select(p => new {
                        id = p.User.Id,
                        email = p.User.Email,
                        full_name = p.User.Name,
                        iban = p.User.Iban,
                        role = p.User.Role,
                    })
                    .OrderBy(u => u.id)
                    .ToList(),
                operations = x
                    .t.Operations.Select(o => new {
                        id = o.Id,
                        title = o.Title,
                        amount = o.Amount,
                        operation_date = o.OperationDate,
                        initiator = o.InitiatorId,
                        created_at = o.CreatedAt,
                        repartitions = o
                            .Repartitions.Select(r => new { user = r.UserId, weight = r.Weight })
                            .OrderBy(r => r.user)
                            .ToList(),
                    })
                    .ToList(),
            });
        var data = await query.ToListAsync();
        return Ok(data);
    }
    
    // GET: rpc/check_tricount_title_available?title=
[AllowAnonymous] // volontair
[HttpGet("check_tricount_title_available")]
public async Task<IActionResult> CheckTricountTitleAvailable([FromQuery] string title)
{
        if (string.IsNullOrWhiteSpace(title)) {
            return BadRequest("no title");
        }
        title = title.Trim();
        var exists = await context.Tricounts.AnyAsync(t => EF.Functions.ILike(t.Title, title)); // attention fonctionne qu'avc postgres 
    return Ok(new { available = !exists });
}


}
