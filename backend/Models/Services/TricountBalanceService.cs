using Microsoft.EntityFrameworkCore;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

namespace TricountApp.Models.Services;

public class TricountBalanceService
{
    private readonly TricountContext _context;

    public TricountBalanceService(TricountContext context)
    {
        _context = context;
    }

    public async Task<List<TricountBalanceDto>> GetBalance(int tricountId, int userId)
    {
        var tricount = await _context.Tricounts
            .Include(t => t.Participants)
            .FirstOrDefaultAsync(t => t.Id == tricountId);

        if (tricount is null)
            throw new TricountNotFoundException();

        var role = await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.Role)
            .FirstOrDefaultAsync();

        var isAdmin = role == Roles.Admin;
        var isParticipant =
            tricount.CreatorId == userId ||
            tricount.Participants.Any(p => p.UserId == userId);

        if (!isAdmin && !isParticipant)
            throw new AccessDeniedException();

        var operations = await _context.Operations
            .Include(o => o.Repartitions)
            .Where(o => o.TricountId == tricountId)
            .ToListAsync();

        var partIds = tricount.Participants
            .Select(p => p.UserId)
            .OrderBy(id => id)
            .ToList();

        var paidBy = operations
            .GroupBy(o => o.InitiatorId)
            .ToDictionary(g => g.Key, g => g.Sum(o => o.Amount));

        var dueBy = new Dictionary<int, decimal>();

        foreach (var op in operations)
        {
            var w = op.Repartitions.Sum(r => r.Weight);
            if (w == 0) continue;

            foreach (var rep in op.Repartitions)
            {
                var share = op.Amount * rep.Weight / w;
                if (!dueBy.ContainsKey(rep.UserId))
                    dueBy[rep.UserId] = 0m;

                dueBy[rep.UserId] += share;
            }
        }

        static decimal Trunc2(decimal x) => Math.Truncate(x * 100m) / 100m;

        return partIds.Select(uid =>
        {
            paidBy.TryGetValue(uid, out var paid);
            dueBy.TryGetValue(uid, out var due);

            return new TricountBalanceDto
            {
                UserId = uid,
                Paid = (double)Trunc2(paid),
                Due = (double)Trunc2(due),
                Balance = (double)Trunc2(paid - due)
            };
        }).ToList();
    }
}

public class TricountNotFoundException : Exception { }
public class AccessDeniedException : Exception { }
