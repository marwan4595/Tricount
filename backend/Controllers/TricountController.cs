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
    private readonly IMapper _mapper = mapper;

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

        // recupere le user pour connaitre son role
        var currentUser = await context
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId);

        if (currentUser is null)
            return Unauthorized();

        var isAdmin = currentUser.Role == Roles.Admin;

        // base query avec les includes necessaires
        IQueryable<Tricount> tricountsQuery = context
            .Tricounts.AsNoTracking()
            .Include(t => t.Participants)
            .ThenInclude(p => p.User)
            .Include(t => t.Operations)
            .ThenInclude(o => o.Repartitions);

        // filtre différent selon le role
        if (!isAdmin)
        {
            tricountsQuery = tricountsQuery.Where(t =>
                t.CreatorId == userId || t.Participants.Any(p => p.UserId == userId)
            );
            // si admin alors pas de filtre sur les tricounts
        }

        // calcule la last operation date pour trier comme avant
        var tricountsOrdered = await tricountsQuery
            .Select(t => new
            {
                Tricount = t,
                LastOp = t.Operations.Max(o => (DateTime?)o.CreatedAt) ?? t.CreatedAt,
            })
            .OrderByDescending(x => x.LastOp)
            .Select(x => x.Tricount)
            .ToListAsync();

        // Mapping vers DTO
        var dtoList = _mapper.Map<List<TricountDto>>(tricountsOrdered);

        // ordre des participants et repartitions
        foreach (var t in dtoList)
        {
            // trie les participants
            t.Participants = t.Participants.OrderBy(p => p.FullName).ToList();

            // trie les opérations par CreatedAt décroissant
            t.Operations = t.Operations.OrderByDescending(o => o.CreatedAt).ToList();

            foreach (var op in t.Operations)
            {
                op.Repartitions = op.Repartitions.OrderBy(r => r.UserId).ToList();
            }
        }

        return Ok(dtoList);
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
        var userId = int.Parse(user);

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
    public async Task<IActionResult> DeleteTricount([FromQuery] int id)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier); // cherche le user dans le token
        if (string.IsNullOrEmpty(user))
        {
            return Unauthorized(); //si user null aps dans le token pas autoriser
        }
        var userId = int.Parse(user);

        var tricount = await context.Tricounts.FindAsync(id);
        if (tricount is null)
        {
            return NotFound();
        }

        if (tricount.CreatorId != userId)
        {
            return Forbid("Only creator can delete this tricount");
        }
        context.Tricounts.Remove(tricount);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("save_tricount")]
    public async Task<IActionResult> SaveTricount([FromBody] Tricount body)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
            return Unauthorized();
        var userId = int.Parse(userIdStr);

        if (string.IsNullOrWhiteSpace(body.Title))
            return BadRequest("title required");
        body.Title = body.Title.Trim();

        //
        var participantIds = (body.Participants ?? new List<Participation>())
            .Select(p => p.UserId)
            .Distinct()
            .ToList();

        if (!participantIds.Contains(userId))
            participantIds.Add(userId);

        var existingUserIds = await context
            .Users.Where(u => participantIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();
        if (existingUserIds.Count != participantIds.Count)
            return BadRequest("one or more participant ids are invalid");

        var tricount = new Tricount
        {
            Title = body.Title,
            Description = body.Description,
            CreatedAt = DateTime.UtcNow,
            CreatorId = userId,
        };

        foreach (var pid in participantIds)
            tricount.Participants.Add(new Participation { UserId = pid });

        context.Tricounts.Add(tricount);
        await context.SaveChangesAsync();

        return Created($"rpc/save_tricount?id={tricount.Id}", new { id = tricount.Id });
    }

    [HttpPost("delete_operation")]
    public async Task<IActionResult> DeleteOperation([FromQuery] int id)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdStr))
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdStr);

        var op = await context.Operations.FirstOrDefaultAsync(o => o.Id == id);
        if (op is null)
            return NotFound("operation not found");

        //verif admin ou participant
        var isAdmin = User.IsInRole("admin");
        if (!isAdmin)
        {
            // doit participer au tricount de l’opération
            var participates = await context.Participations.AnyAsync(p =>
                p.TricountId == op.TricountId && p.UserId == userId
            );
            if (!participates)
                return Forbid("access denied");
        }

        context.Operations.Remove(op); // Repartitions supprimées via cascade
        await context.SaveChangesAsync();
        return NoContent();
    }
}
