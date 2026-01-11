using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

namespace TricountApp.Models.Services;

public class TricountService
{
    private readonly TricountContext _context;
    private readonly IMapper _mapper;

    public TricountService(TricountContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    private async Task<bool> UserIsAdminAsync(int userId, CancellationToken ct = default)
    {
        var role = await _context
            .Users.Where(u => u.Id == userId)
            .Select(u => u.Role)
            .SingleOrDefaultAsync(ct);

        return role == Roles.Admin;
    }

    // Logique métier complète de save_tricount (création ou update)

    public async Task<(bool ok, string? errorMessage, TricountDto? tricount)> SaveTricountAsync(
        SaveTricountDto dto,
        int userId,
        CancellationToken ct = default
    )
    {
        var isAdmin = await UserIsAdminAsync(userId, ct);

        dto.Title = dto.Title.Trim();

        var participantIds = (dto.Participants ?? new List<int>()).Distinct().ToList();

        if (!isAdmin && !participantIds.Contains(userId))
            participantIds.Add(userId);

        var existingUserIds = await _context
            .Users.Where(u => participantIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (existingUserIds.Count != participantIds.Count)
            return (false, "one or more participant ids are invalid", null);

        Tricount tricount;

        if (dto.Id == 0)
        {
            // CRÉATION
            tricount = new Tricount
            {
                Title = dto.Title,
                Description = dto.Description,
                CreatedAt = DateTime.UtcNow,
                CreatorId = userId,
            };

            foreach (var pid in participantIds)
                tricount.Participants.Add(new Participation { UserId = pid });

            _context.Tricounts.Add(tricount);
        }
        else
        {
            // MODIFICATION
            tricount = await _context
                .Tricounts.Include(t => t.Participants)
                .ThenInclude(p => p.User)
                .Include(t => t.Operations)
                .ThenInclude(o => o.Repartitions)
                .FirstOrDefaultAsync(t => t.Id == dto.Id, ct);

            if (tricount is null)
                return (false, "access denied", null);

            var isParticipant =
                tricount.CreatorId == userId || tricount.Participants.Any(p => p.UserId == userId);

            if (!isAdmin && !isParticipant)
                return (false, "access denied", null);

            // pas retirer un user impliqué dans des opérations
            var usersWithExpense = tricount
                .Operations.SelectMany(o =>
                    o.Repartitions.Select(r => r.UserId).Append(o.InitiatorId)
                )
                .Distinct()
                .ToList();

            if (usersWithExpense.Any(uid => !participantIds.Contains(uid)))
            {
                return (
                    false,
                    "You cannot remove a participant implied in operations for this tricount",
                    null
                );
            }

            // pas retirer le créateur
            if (!participantIds.Contains(tricount.CreatorId))
            {
                return (
                    false,
                    "You cannot remove the participation of the owner of a tricount",
                    null
                );
            }

            tricount.Title = dto.Title;
            tricount.Description = dto.Description;

            tricount.Participants.Clear();
            foreach (var pid in participantIds)
            {
                tricount.Participants.Add(
                    new Participation { TricountId = tricount.Id, UserId = pid }
                );
            }
        }

        await _context.SaveChangesAsync(ct);

        // Recharge le tricount complet comme avant et map vers DTO
        var tricountFull = await _context
            .Tricounts.AsNoTracking()
            .Where(t => t.Id == tricount.Id)
            .Include(t => t.Participants)
            .ThenInclude(p => p.User)
            .Include(t => t.Operations)
            .ThenInclude(o => o.Repartitions)
            .SingleAsync(ct);

        var resultDto = _mapper.Map<TricountDto>(tricountFull);

        // tri
        resultDto.Participants = resultDto.Participants.OrderBy(p => p.FullName).ToList();

        resultDto.Operations = resultDto
            .Operations.OrderByDescending(o => o.OperationDate)
            .ThenByDescending(o => o.Id)
            .ToList();

        foreach (var opDto in resultDto.Operations)
        {
            opDto.Repartitions = opDto.Repartitions.OrderBy(r => r.UserId).ToList();
        }

        return (true, null, resultDto);
    }

    public async Task<List<TricountDto>> GetMyTricountsAsync(int userId)
    {
        var currentUser = await _context
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId);
        if (currentUser is null)
            throw new AccessDeniedException();

        var isAdmin = currentUser.Role == Roles.Admin;

        IQueryable<Tricount> q = _context
            .Tricounts.AsNoTracking()
            .Include(t => t.Participants)
            .ThenInclude(p => p.User)
            .Include(t => t.Operations)
            .ThenInclude(o => o.Repartitions);

        if (!isAdmin)
            q = q.Where(t => t.CreatorId == userId || t.Participants.Any(p => p.UserId == userId));

        var tricounts = await q.Select(t => new
            {
                Tricount = t,
                LastOp = t.Operations.Max(o => (DateTime?)o.CreatedAt) ?? t.CreatedAt,
            })
            .OrderByDescending(x => x.LastOp)
            .Select(x => x.Tricount)
            .ToListAsync();

        var dtoList = _mapper.Map<List<TricountDto>>(tricounts);

        // tri attendu par tests
        foreach (var t in dtoList)
        {
            t.Participants = t.Participants.OrderBy(p => p.FullName).ToList();
            t.Operations = t.Operations.OrderByDescending(o => o.CreatedAt).ToList();
            foreach (var op in t.Operations)
                op.Repartitions = op.Repartitions.OrderBy(r => r.UserId).ToList();
        }

        return dtoList;
    }

    public async Task<bool> DeleteTricountAsync(int tricountId, int userId, bool isAdmin)
    {
        var tricount = await _context.Tricounts.FindAsync(tricountId);
        if (tricount is null)
            return false;

        if (!isAdmin && tricount.CreatorId != userId)
            throw new AccessDeniedException();

        _context.Tricounts.Remove(tricount);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsTitleAvailableAsync(string title, int tricountId, int userId)
    {
        title = title.Trim();
        var exists = await _context
            .Tricounts.Where(t => t.CreatorId == userId)
            .Where(t => t.Id != tricountId)
            .AnyAsync(t => EF.Functions.ILike(t.Title, title));
        return !exists;
    }
}
