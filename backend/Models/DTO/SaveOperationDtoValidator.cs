using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

public class SaveOperationDtoValidator : AbstractValidator<SaveOperationDto>
{
    public SaveOperationDtoValidator(TricountContext context, int currentUserId) {
        // title
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.");

        // amount >0
        RuleFor(x => x.Amount)
            .Must(a => {
                // que 2 chiffre aprs la virgule
                var truncated = Math.Truncate(a * 100m) / 100m;
                return truncated > 0m;
            })
            .WithMessage("Amount must be greater than 0.");
        // initiator
        RuleFor(x => x.Initiator)
            .GreaterThan(0).WithMessage("Initiator is required.");

        // repartition not null ou vide
        RuleFor(x => x.Repartitions)
            .NotNull().WithMessage("Repartitions list must not be empty.")
            .Must(r => r.Count > 0)
            .WithMessage("Repartitions list must not be empty.");

        //weight > 0
        RuleForEach(x => x.Repartitions).ChildRules(rep => {
            rep.RuleFor(r => r.Weight)
                .GreaterThan(0).WithMessage("Weight must be greater than 0");
        });

        // repartition not null ou vide
        RuleFor(x => x.Repartitions)
            .NotNull().WithMessage("Repartitions list must not be empty.")
            .Must(r => r.Count > 0)
            .WithMessage("Repartitions list must not be empty.");

        // les users des répartitions doivent exister ET être participants du tricount
        RuleFor(x => x.Repartitions)
            .MustAsync(async (dto, reps, ct) => {
                var userIds = reps.Select(r => r.User).Distinct().ToList();
                if (userIds.Count == 0)
                    return false;

                // vérifie qu'ils existent dans Users
                var existingUserIds = await context.Users
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => u.Id)
                    .ToListAsync(ct);

                if (existingUserIds.Count != userIds.Count)
                    return false;

                // vérifie qu'ils participent au tricount
                var participantIds = await context.Participations
                    .Where(p => p.TricountId == dto.TricountId && userIds.Contains(p.UserId))
                    .Select(p => p.UserId)
                    .Distinct()
                    .ToListAsync(ct);

                return participantIds.Count == userIds.Count;
            })
            .WithMessage("All repartition users must be valid participants of the tricount.");

        // doublon dans repartitions
        RuleFor(x => x.Repartitions)
            .Must(r => r.Select(rr => rr.User).Distinct().Count() == r.Count)
            .WithMessage("Repartitions must not contain duplicate users.");

        RuleFor(x => x.TricountId)
            .MustAsync(async (dto, tricountId, ct) =>
                await context.Tricounts.AnyAsync(t => t.Id == tricountId, ct)
            )
            .WithMessage("tricount not found");


        RuleFor(x => x.TricountId)
            .MustAsync(async (dto, tricountId, ct) => {
                var role = await context.Users
                    .Where(u => u.Id == currentUserId)
                    .Select(u => u.Role)
                    .FirstOrDefaultAsync(ct);


                if (role == Roles.Admin) return true;


                return await context.Participations
                    .AnyAsync(p => p.TricountId == tricountId && p.UserId == currentUserId, ct);
            })
            .WithMessage("access denied");

        RuleFor(x => x.Initiator)
            .MustAsync(async (dto, initiatorId, ct) => {
                var exists = await context.Users.AnyAsync(u => u.Id == initiatorId, ct);
                if (!exists) return false;

                return await context.Participations
                    .AnyAsync(p => p.TricountId == dto.TricountId && p.UserId == initiatorId, ct);
            })
        .WithMessage("initiator must be a participant of the tricount");

        // plage raisonnable
        RuleFor(x => x.OperationDate)
            .GreaterThan(new DateOnly(2000, 1, 1))
                .WithMessage("operation date is too old.")
            .LessThan(new DateOnly(2100, 1, 1))
                .WithMessage("operation date is too far in the future.");


    }
}
