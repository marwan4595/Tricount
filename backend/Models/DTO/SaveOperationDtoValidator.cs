using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

public class SaveOperationDtoValidator : AbstractValidator<SaveOperationDto>
{
    public SaveOperationDtoValidator(TricountContext context, int currentUserId)
    {
        // title
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.");

        // amount
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        // initiator
        RuleFor(x => x.Initiator)
            .GreaterThan(0).WithMessage("Initiator is required.");

        // repartition
        RuleFor(x => x.Repartitions)
            .NotNull().WithMessage("Repartitions list must not be empty.")
            .Must(r => r.Count > 0)
            .WithMessage("Repartitions list must not be empty.");

        
        RuleFor(x => x.TricountId)
            .MustAsync(async (dto, tricountId, ct) =>
                await context.Tricounts.AnyAsync(t => t.Id == tricountId, ct)
            )
            .WithMessage("tricount not found");

        
        RuleFor(x => x.TricountId)
            .MustAsync(async (dto, tricountId, ct) =>
            {
                var role = await context.Users
                    .Where(u => u.Id == currentUserId)
                    .Select(u => u.Role)
                    .FirstOrDefaultAsync(ct);

                
                if (role == Roles.Admin) return true;

                
                return await context.Participations
                    .AnyAsync(p => p.TricountId == tricountId && p.UserId == currentUserId, ct);
            })
            .WithMessage("access denied");
    }
}
