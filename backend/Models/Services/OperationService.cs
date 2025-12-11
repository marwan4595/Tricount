using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

namespace TricountApp.Models.Services;

public class OperationService
{
    private readonly TricountContext _context;
    private readonly IMapper _mapper;

    public OperationService(TricountContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }


    // Crée ou met à jour une opération à partir du DTO.
    public async Task<OperationDto?> SaveOperationAsync(SaveOperationDto dto)
    {
        Operation op;

        if (dto.Id == 0)
        {
            // ---------- CRÉATION ----------
            op = new Operation
            {
                Title = dto.Title.Trim(),
                Amount = dto.Amount,
                OperationDate = dto.OperationDate,
                CreatedAt = DateTime.UtcNow,
                TricountId = dto.TricountId,
                InitiatorId = dto.Initiator,
            };

            foreach (var r in dto.Repartitions)
            {
                op.Repartitions.Add(new Repartition
                {
                    UserId = r.User,
                    Weight = r.Weight
                });
            }

            _context.Operations.Add(op);
        }
        else
        {
            // ---------- MODIFICATION ----------
            op = await _context.Operations
                .Include(o => o.Repartitions)
                .FirstOrDefaultAsync(o => o.Id == dto.Id);

            if (op is null)
            {
                
                return null;
            }

            op.Title = dto.Title.Trim();
            op.Amount = dto.Amount;
            op.OperationDate = dto.OperationDate;
            op.InitiatorId = dto.Initiator;

            
            op.Repartitions.Clear();
            foreach (var r in dto.Repartitions)
            {
                op.Repartitions.Add(new Repartition
                {
                    OperationId = op.Id,
                    UserId = r.User,
                    Weight = r.Weight
                });
            }
        }

        await _context.SaveChangesAsync();

        var opFull = await _context.Operations
            .Include(o => o.Repartitions)
            .FirstAsync(o => o.Id == op.Id);

        return _mapper.Map<OperationDto>(opFull);
    }
}
