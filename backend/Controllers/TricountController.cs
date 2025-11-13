using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.UserSecrets;
using TricountApp.Models;
using TricountApp.Models.Entities;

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
    public async Task<IActionResult> GetMyTricounts()
    {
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
            .Select(t => new
            {
                t,
                lastOp = t.Operations.Max(o => (DateTime?)o.CreatedAt) ?? t.CreatedAt,
            })
            .OrderByDescending(x => x.lastOp)
            .Select(x => new
            {
                id = x.t.Id,
                title = x.t.Title,
                description = x.t.Description,
                created_at = x.t.CreatedAt,
                creator = x.t.CreatorId,
                participants = x
                    .t.Participants.Select(p => new
                    {
                        id = p.User.Id,
                        email = p.User.Email,
                        full_name = p.User.Name,
                        iban = p.User.Iban,
                        role = p.User.Role,
                    })
                    .OrderBy(u => u.id)
                    .ToList(),
                operations = x
                    .t.Operations.Select(o => new
                    {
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
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest("no title");
        }
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier); // cherche le user dans le token
        if (string.IsNullOrEmpty(user))
        {
            return Unauthorized(); //si user null aps dans le token pas autoriser
        }
        var userId = int.Parse(user);b

        title = title.Trim();
        var exists = await context
            .Tricounts.Where(t =>
                t.CreatorId == userId || t.Participants.Any(p => p.UserId == userId)
            )
            .AnyAsync(t => EF.Functions.ILike(t.Title, title)); // attention fonctionne qu'avc postgres

        return Ok(new { available = !exists });
    }

    [AllowAnonymous] // volontaire
    [HttpPost("delete_tricount")]
    public async Task<IActionResult> DeleteTricount([FromQuery] int id) {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier); // cherche le user dans le token
        if (string.IsNullOrEmpty(user)) {
            return Unauthorized(); //si user null aps dans le token pas autoriser
        }
        var userId = int.Parse(user);

        var tricount = await context.Tricounts.FindAsync(id);
        if (tricount is null) {
            return NotFound();
        }

        if (tricount.CreatorId != userId) {
            return Forbid("Only creator can delete this tricount");
        }
        context.Tricounts.Remove(tricount);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("save_tricount")]
    public async Task<IActionResult> SaveTricount([FromBody] Tricount body) {
        // vérif user
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
            return Unauthorized();
        var userId = int.Parse(userIdStr);

        if (string.IsNullOrWhiteSpace(body.Title)) {
            return BadRequest("title required");
        }
        body.Title = body.Title.Trim();

        var participantIds = (body.ParticipantIds ?? new List<int>()).Distinct().ToList();

        // Créateur toujours participant
        if (!participantIds.Contains(userId))
            participantIds.Add(userId);

        // Vérifier existence des utilisateurs
        var existingUserIds = await context.Users
            .Where(u => participantIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();

        if (existingUserIds.Count != participantIds.Count)
            return BadRequest("one or more participant ids are invalid");

        //tricount
        var tricount = new Tricount {
            Title = body.Title,
            Description = body.Description,
            CreatedAt = DateTime.UtcNow,
            CreatorId = userId
        }

        // participant
        foreach (var pid in body.ParticipantIds) {
            tricount.Participants.Add(new Participation { UserId = pid });
        }

        tricount.Participants.Add(new Participation { UserId = pid });

        context.Tricounts.Add(tricount);
        await context.SaveChangesAsync();

        return Created($"rpc/save_tricount?id={tricount.Id}", tricount);
    }

    [HttpPost("delete_operation")]
    public async Task<IActionResult> DeleteOperation([FromBody] DeleteOperationBody body) {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr)) {
            return Unauthorized();
        } 
        var userId = int.Parse(userIdStr);

        var op = await context.Operations
            .Include(o => o.Tricount)
            .FirstOrDefaultAsync(o => o.Id == body.Id);

        if (op is null) {
            return NotFound("operation not found");
        }
        //verif admin ou participant
        var isAdmin = User.IsInRole("admin");

        if (!isAdmin) {
            // doit participer au tricount de l’opération
            var participates = await context.Participations
                .AnyAsync(p => p.TricountId == op.TricountId && p.UserId == userId);
            if (!participates) return Forbid("access denied");
        }
        
        context.Operations.Remove(op); // Repartitions supprimées via cascade
        await context.SaveChangesAsync();
        return NoContent();
    }
        
    
}
