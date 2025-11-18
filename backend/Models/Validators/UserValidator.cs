using FluentValidation;
using TricountApp.Helpers;
using TricountApp.Models;
using TricountApp.Models.Entities;

namespace TricountApp.Models.Validators;

public class UserValidator : AbstractValidator<User>
{
    private readonly TricountContext _context;

    public UserValidator(TricountContext context)
    {
        _context = context;

        RuleFor(u => u.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Invalid email format.");

        RuleFor(u => u.Password)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(3)
            .WithMessage("Password must be at least 3 characters long.");

        RuleFor(u => u.Name)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MinimumLength(3)
            .WithMessage("Full name is too short.");

        RuleFor(u => u.Iban)
            .Matches(@"^BE\d{2} \d{4} \d{4} \d{4}$")
            .When(u => !string.IsNullOrWhiteSpace(u.Iban))
            .WithMessage("Invalid IBAN format.");
    }
}
