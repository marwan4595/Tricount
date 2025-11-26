using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;
using TricountApp.Models.Dtos;
using TricountApp.Models.Entities;

namespace TricountApp.Models.Validators;

public class SaveTricountDtoValidator : AbstractValidator<SaveTricountDto> {
    public SaveTricountDtoValidator(TricountContext context, int currentUserId) {

        // Titre : obligatoire + min 3 caractères
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MinimumLength(3).WithMessage("Title must be at least 3 characters long.")
            .Must(title => !string.IsNullOrWhiteSpace(title))
                .WithMessage("Title is required.")
            // Unicité du titre pour un créateur donné (hors tricount qu'on édite)
            .MustAsync(async (dto, title, ct) => {
                var normalized = title.Trim();

                return !await context.Tricounts
                    .Where(t => t.CreatorId == currentUserId && t.Id != dto.Id)
                    .AnyAsync(t => EF.Functions.ILike(t.Title, normalized), ct);
            })
            .WithMessage("Title already exists for this creator.");

        // Description : si fournie → min 3 caractères
        RuleFor(x => x.Description)
            .MinimumLength(3)
            .When(x => !string.IsNullOrWhiteSpace(x.Description))
            .WithMessage("Description must be at least 3 characters long.");

        // Participants : la liste doit exister (on ajoutera le créateur côté serveur)
        RuleFor(x => x.Participants)
            .NotNull().WithMessage("Participants list is required.");
        // Optionnel : tu peux forcer au moins 1 participant (en plus du créateur)
        // .Must(p => p.Count > 0).WithMessage("At least one participant is required.");
    }
}
