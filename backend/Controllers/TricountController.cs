using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;
using TricountApp.Models.Validators;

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
    public ActionResult<string> Ping() {
        return "\"Hello from project prid-2526-a07!\"";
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


    [HttpPost("check_tricount_title_available")]
    public async Task<IActionResult> CheckTricountTitleAvailable(
        [FromBody] CheckTricountTitleAvailableDto body) {

        if (body == null || string.IsNullOrWhiteSpace(body.Title))
            return BadRequest("no title");

        var user = User.FindFirstValue(ClaimTypes.NameIdentifier); // cherche le user dans le token
        if (!int.TryParse(user, out var userId))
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
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier); // cherche le user dans le token
        if (!int.TryParse(user, out var userId)) {
            return Unauthorized();
        }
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

    //testrunner 15/19
    [HttpPost("save_operation")]
    public async Task<IActionResult> SaveOperation([FromBody] SaveOperationDto dto) {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var validator = new SaveOperationDtoValidator(context, userId);
        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid)
            return BadRequest(new { Errors = validationResult.Errors.Select(e => e.ErrorMessage) });

        if (dto.Id == 0) {
            var op = new Operation {
                Title = dto.Title.Trim(),
                Amount = dto.Amount,
                OperationDate = dto.OperationDate,
                CreatedAt = DateTime.UtcNow,
                TricountId = dto.TricountId,
                InitiatorId = dto.Initiator,
            };


            foreach (var r in dto.Repartitions) {
                op.Repartitions.Add(new Repartition {
                    UserId = r.User,
                    Weight = r.Weight
                });
            }
            context.Operations.Add(op);


            await context.SaveChangesAsync();

            var result = await context.Operations
                            .Include(o => o.Repartitions)
                            .Where(o => o.Id == op.Id)
                            .Select(o => new {
                                id = o.Id,
                                title = o.Title,
                                amount = o.Amount,
                                operation_date = o.OperationDate,
                                initiator = o.InitiatorId,
                                created_at = o.CreatedAt,
                                repartitions = o.Repartitions
                                .Select(r => new { user = r.UserId, weight = r.Weight })
                                .ToList()
                            }).SingleAsync();
            return Ok(result);

        } else {
            var existingOp = await context.Operations
                            .Include(o => o.Repartitions)
                            .FirstOrDefaultAsync(o => o.Id == dto.Id);

            if (existingOp == null) {
                return BadRequest(new { Errors = new[] { "operation not found" } });
            }
            existingOp.Title = dto.Title.Trim();
            existingOp.Amount = dto.Amount;
            existingOp.OperationDate = dto.OperationDate;
            existingOp.InitiatorId = dto.Initiator;

            existingOp.Repartitions.Clear();
            foreach (var r in dto.Repartitions) {
                existingOp.Repartitions.Add(new Repartition {
                    UserId = r.User,
                    Weight = r.Weight,
                });
            }
            await context.SaveChangesAsync();

            var updated = await context.Operations
                            .Include(o => o.Repartitions)
                            .Where(o => o.Id == existingOp.Id)
                            .Select(o => new {
                                id = o.Id,
                                title = o.Title,
                                amount = o.Amount,
                                operation_date = o.OperationDate,
                                initiator = o.InitiatorId,
                                created_at = o.CreatedAt,
                                repartitions = o.Repartitions
                                .Select(r => new { user = r.UserId, weight = r.Weight })
                                .ToList()
                            }).SingleAsync();
            return Ok(updated);
        }
    }

    [HttpPost("save_tricount")]
    public async Task<IActionResult> SaveTricount([FromBody] SaveTricountDto dto) {
        // user connecté
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var currentUserRole = await context.Users
              .Where(u => u.Id == userId)
              .Select(u => u.Role)
              .FirstOrDefaultAsync();

        var isAdmin = currentUserRole == Roles.Admin;

        // Validation via FluentValidation
        var validator = new SaveTricountDtoValidator(context, userId);
        var validationResult = await validator.ValidateAsync(dto);

        if (!validationResult.IsValid) {
            // format d’erreur simple, lisible, et conforme à ce que ton prof attend
            return BadRequest(new {
                Errors = validationResult.Errors.Select(e => e.ErrorMessage)
            });
        }

        dto.Title = dto.Title.Trim();

        // Participants : liste d’ids envoyée par le client
        var participantIds = (dto.Participants ?? new List<int>())
            .Distinct()
            .ToList();

        // ajoute toujours le créateur mais pas l'admin
        if (!isAdmin && !participantIds.Contains(userId))
            participantIds.Add(userId);

        // Vérifier que tous les participants existent
        var existingUserIds = await context.Users
            .Where(u => participantIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync();

        if (existingUserIds.Count != participantIds.Count)
            return BadRequest(new { Errors = new[] { "one or more participant ids are invalid" } });

        Tricount tricount;

        if (dto.Id == 0) {
            // ---------- CRÉATION ----------
            tricount = new Tricount {
                Title = dto.Title,
                Description = dto.Description,
                CreatedAt = DateTime.UtcNow,   // respect de la règle "auto"
                CreatorId = userId,            // créateur fixé ici → non modifiable
            };

            foreach (var pid in participantIds)
                tricount.Participants.Add(new Participation { UserId = pid });

            context.Tricounts.Add(tricount);
        } else {
            // ---------- MODIFICATION ----------
            tricount = await context.Tricounts
                .Include(t => t.Participants)
                .Include(t => t.Operations)
                    .ThenInclude(o => o.Repartitions)
                .FirstOrDefaultAsync(t => t.Id == dto.Id);

            if (tricount is null)
                return BadRequest(new { Errors = new[] { "access denied" } });

            // Propriétaire ou participant ?
            var isParticipant = tricount.CreatorId == userId
                || tricount.Participants.Any(p => p.UserId == userId);

            if (!isAdmin && !isParticipant)
                return BadRequest(new { Errors = new[] { "access denied" } });

            // Interdiction de retirer un user impliqué dans des opérations
            var usersWithExpense = tricount.Operations
                .SelectMany(o => o.Repartitions.Select(r => r.UserId)
                    .Append(o.InitiatorId))
                .Distinct()
                .ToList();

            if (usersWithExpense.Any(uid => !participantIds.Contains(uid))) {
                return BadRequest(new {
                    Errors = new[] {
                    "You cannot remove a participant implied in operations for this tricount"
                }
                });
            }

            // Interdiction de retirer le créateur
            if (!participantIds.Contains(tricount.CreatorId)) {
                return BadRequest(new {
                    Errors = new[] {
                    "You cannot remove the participation of the owner of a tricount"
                }
                });
            }

            // Ici on respecte bien : créateur et created_at ne changent pas
            tricount.Title = dto.Title;
            tricount.Description = dto.Description;

            // Mettre à jour les participations
            tricount.Participants.Clear();
            foreach (var pid in participantIds) {
                tricount.Participants.Add(new Participation {
                    TricountId = tricount.Id,
                    UserId = pid
                });
            }
        }

        await context.SaveChangesAsync();


        var result = await context.Tricounts
            .Where(t => t.Id == tricount.Id)
            .Select(t => new {
                id = t.Id,
                title = t.Title,
                description = t.Description,
                created_at = t.CreatedAt,
                creator = t.CreatorId,
                participants = t.Participants
                    .Select(p => new {
                        id = p.User.Id,
                        email = p.User.Email,
                        full_name = p.User.Name,
                        iban = p.User.Iban,
                        role = p.User.Role,
                    })
                    .OrderBy(u => u.id)
                    .ToList(),
                operations = t.Operations
                    .OrderByDescending(o => o.OperationDate)
                    .ThenByDescending(o => o.Id)
                    .Select(o => new {
                        id = o.Id,
                        title = o.Title,
                        amount = o.Amount,
                        operation_date = o.OperationDate,
                        initiator = o.InitiatorId,
                        created_at = o.CreatedAt,
                        repartitions = o.Repartitions
                            .OrderBy(r => r.UserId)
                            .Select(r => new { user = r.UserId, weight = r.Weight })
                            .ToList(),
                    })
                    .ToList(),
            })
            .SingleAsync();

        // Les tests Postman attendent un 200 OK avec l’objet complet du tricount
        return Ok(result);
    }

    [HttpPost("delete_operation")]
    public async Task<IActionResult> DeleteOperation([FromBody] DeleteOperationDto body) {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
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
        // Vérifier que l'utilisateur est connecté
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        // Vérifier que le tricount existe
        var tricount = await context.Tricounts
        .Include(t => t.Participants)
        .FirstOrDefaultAsync(t => t.Id == tricount_id);

        if (tricount is null)
            return StatusCode(404, new { message = "tricount not found" });

        var currentUserRole = await context.Users
        .Where(u => u.Id == userId)
        .Select(u => u.Role)
        .FirstOrDefaultAsync();

        var isAdmin = currentUserRole == Roles.Admin;

        // utilisateur est créateur ou participant
        var isParticipant = tricount.CreatorId == userId
            || tricount.Participants.Any(p => p.UserId == userId);

        if (!isAdmin && !isParticipant)
            return Forbid("access denied");

        // opérations du tricount avec répartitions
        var operations = await context.Operations
            .Include(o => o.Repartitions)
            .Where(o => o.TricountId == tricount_id)
            .ToListAsync();


        // participants du tricount
        var participantIds = await context.Participations
            .Where(p => p.TricountId == tricount_id)
            .Select(p => p.UserId)
            .Distinct()
            .OrderBy(id => id)
            .ToListAsync();

        //payé
        var paidByUser = operations
            .GroupBy(o => o.InitiatorId)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(o => o.Amount)
        );

        //a payé
        var dueByUser = new Dictionary<int, decimal>();

        foreach (var op in operations) {
            var totalWeight = op.Repartitions.Sum(r => r.Weight);
            if (totalWeight == 0)
                continue;

            foreach (var rep in op.Repartitions) {
                var share = op.Amount * rep.Weight / totalWeight;

                if (!dueByUser.ContainsKey(rep.UserId))
                    dueByUser[rep.UserId] = 0m;

                dueByUser[rep.UserId] += share;
            }
        }

        static decimal Trunc2(decimal value)
        => Math.Truncate(value * 100m) / 100m;

        var result = participantIds
       .Select(uid => {
           paidByUser.TryGetValue(uid, out var paid);
           dueByUser.TryGetValue(uid, out var due);

           var paidTrunc = Trunc2(paid);
           var dueTrunc = Trunc2(due);
           var balanceTrunc = Trunc2(paid - due);

           return new {
               user = uid,
               paid = (double)paidTrunc,
               due = (double)dueTrunc,
               balance = (double)balanceTrunc
           };
       })
       .ToList();

        return Ok(result);

    }

}
