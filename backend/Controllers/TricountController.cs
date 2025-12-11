using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;
using TricountApp.Models.Validators;
using TricountApp.Models.Services;
namespace TricountApp.Controllers;

[Route("rpc")]
[ApiController]
[Authorize]
public class TricountController(TricountContext context, IMapper mapper,
TricountService tricountService,
OperationService operationService,
TricountBalanceService balanceService) : ControllerBase
{
    private readonly IMapper _mapper = mapper;
    private readonly TricountService _tricountService = tricountService;
    private readonly OperationService _operationService = operationService;
    private readonly TricountBalanceService _balanceService = balanceService;

    // GET: rpc/ping
    [AllowAnonymous]
    [HttpGet("ping")]
    public ActionResult<string> Ping() {
        return "\"Hello from project prid-2526-a07!\"";
    }

    private bool TryGetCurrentUserId(out int userId) {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdStr, out userId);
    }

    // POST: rpc/reset_database
    [AllowAnonymous]
    [HttpPost("reset_database")]
    public async Task<ActionResult> ResetDatabase() {
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();
        return NoContent();
    }

    //GET: rpc/get_my_tricounts
    [HttpGet("get_my_tricounts")]
    public async Task<IActionResult> GetMyTricounts() {
        //s'assurer qu il y a un user connecter

        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();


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
        if (!isAdmin) {
            tricountsQuery = tricountsQuery.Where(t =>
                t.CreatorId == userId || t.Participants.Any(p => p.UserId == userId)
            );
            // si admin alors pas de filtre sur les tricounts
        }

        // calcule la last operation date pour trier comme avant
        var tricountsOrdered = await tricountsQuery
            .Select(t => new {
                Tricount = t,
                LastOp = t.Operations.Max(o => (DateTime?)o.CreatedAt) ?? t.CreatedAt,
            })
            .OrderByDescending(x => x.LastOp)
            .Select(x => x.Tricount)
            .ToListAsync();

        // Mapping vers DTO
        var dtoList = _mapper.Map<List<TricountDto>>(tricountsOrdered);

        // ordre des participants et repartitions
        foreach (var t in dtoList) {
            // trie les participants
            t.Participants = t.Participants.OrderBy(p => p.FullName).ToList();

            // trie les opérations par CreatedAt décroissant
            t.Operations = t.Operations.OrderByDescending(o => o.CreatedAt).ToList();

            foreach (var op in t.Operations) {
                op.Repartitions = op.Repartitions.OrderBy(r => r.UserId).ToList();
            }
        }

        return Ok(dtoList);
    }


    [HttpPost("check_tricount_title_available")]
    public async Task<IActionResult> CheckTricountTitleAvailable(
        [FromBody] CheckTricountTitleAvailableDto body) {

        if (body == null || string.IsNullOrWhiteSpace(body.Title))
            return BadRequest("no title");

        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        var title = body.Title.Trim();
        // vérifier uniquement les tricount créés par l'utilisateur
        var exists = await context.Tricounts
            .Where(t => t.CreatorId == userId)
            .Where(t => t.Id != body.TricountId)
            .AnyAsync(t => EF.Functions.ILike(t.Title, title));

        return Ok(!exists);
    }


    [HttpPost("delete_tricount")]
    public async Task<IActionResult> DeleteTricount([FromBody] DeleteTricountDto body) {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();
        var id = body.TricountId;

        var tricount = await context.Tricounts.FindAsync(id);
        if (tricount is null) {
            return NotFound();
        }

        var isAdmin = User.IsInRole("admin");
        if (!isAdmin && tricount.CreatorId != userId) {
            return BadRequest(new {
                code = "P0001",
                details = (string?)null,
                hint = (string?)null,
                message = "access denied"
            });
        }

        context.Tricounts.Remove(tricount);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("save_operation")]
    public async Task<IActionResult> SaveOperation([FromBody] SaveOperationDto dto) {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        // 1) Validation via FluentValidation (règles métier + droits d’accès)
        var validator = new SaveOperationDtoValidator(context, userId);
        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid) {
            return BadRequest(new {
                Errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        // 2) Logique métier EF + mapping dans le service
        var opDto = await _operationService.SaveOperationAsync(dto);

        if (opDto is null) {
            // Cas : update sur une opération inexistante
            return BadRequest(new { Errors = new[] { "operation not found" } });
        }

        // 3) Retourner l’opération au format DTO (comme attendu par le test_runner)
        return Ok(opDto);
    }



    [HttpPost("save_tricount")]
    public async Task<IActionResult> SaveTricount([FromBody] SaveTricountDto dto) {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        var validator = new SaveTricountDtoValidator(context, userId);
        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid) {
            return BadRequest(new {
                Errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        // logique métier + accès DB délégués au service
        var (ok, errorMessage, tricountDto) = await _tricountService.SaveTricountAsync(dto, userId);

        if (!ok || tricountDto is null) {

            return BadRequest(new {
                Errors = new[] { errorMessage ?? "unknown error" }
            });
        }

        return Ok(tricountDto);
    }



    [HttpPost("delete_operation")]
    public async Task<IActionResult> DeleteOperation([FromBody] DeleteOperationDto body) {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        var op = await context.Operations.FirstOrDefaultAsync(o => o.Id == body.Id);
        if (op is null) {
            // 400 + JSON comme PostgREST
            return BadRequest(new {
                code = "P0001",
                details = (string?)null,
                hint = (string?)null,
                message = "operation not found"
            });
        }

        //verif admin ou participant
        var isAdmin = User.IsInRole(Roles.Admin);
        if (!isAdmin) {
            // doit participer au tricount de l’opération
            var participates = await context.Participations.AnyAsync(p =>
                p.TricountId == op.TricountId && p.UserId == userId
            );
            if (!participates) {
                return BadRequest(new {
                    code = "P0001",
                    details = (string?)null,
                    hint = (string?)null,
                    message = "access denied"
                });
            }
        }

        context.Operations.Remove(op); // Repartitions supprimées via cascade
        await context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("get_tricount_balance")]
    public async Task<IActionResult> GetTricountBalance([FromQuery] int tricount_id) {
        if (!TryGetCurrentUserId(out var userId))
            return Unauthorized();

        try {
            var result = await _balanceService.GetBalance(tricount_id, userId);
            return Ok(result);
        } catch (TricountNotFoundException) {
            return StatusCode(404, new { message = "tricount not found" });
        } catch (AccessDeniedException) {
            return Forbid("access denied");
        }
    }
}
