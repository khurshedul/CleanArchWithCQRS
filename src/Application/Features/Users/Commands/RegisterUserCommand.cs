using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Domain.Entities;
using FluentValidation;
using MediatR;

namespace CleanArchWithCQRS.Application.Features.Users.Commands;

// ─── Command ─────────────────────────────────────────────────────────────────

public record RegisterUserCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string Role = "User") : IRequest<RegisterUserResult>;

public record RegisterUserResult(Guid UserId, string Email, string FullName);

// ─── Validator ────────────────────────────────────────────────────────────────

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    private readonly IUnitOfWork _uow;

    public RegisterUserCommandValidator(IUnitOfWork uow)
    {
        _uow = uow;

        RuleFor(x => x.FirstName)
            .NotEmpty().MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty().MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress()
            .MustAsync(BeUniqueEmailAsync).WithMessage("Email already in use.");

        RuleFor(x => x.Password)
            .NotEmpty().MinimumLength(8)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");
    }

    private async Task<bool> BeUniqueEmailAsync(string email, CancellationToken ct) =>
        !await _uow.Users.ExistsAsync(u => u.Email.Value == email.ToLowerInvariant(), ct);
}

// ─── Handler ──────────────────────────────────────────────────────────────────

public sealed class RegisterUserCommandHandler(
    IUnitOfWork uow,
    IPasswordHasher hasher) : IRequestHandler<RegisterUserCommand, RegisterUserResult>
{
    public async Task<RegisterUserResult> Handle(RegisterUserCommand cmd, CancellationToken ct)
    {
        var role = Enum.TryParse<UserRole>(cmd.Role, ignoreCase: true, out var parsed)
            ? parsed : UserRole.User;

        var passwordHash = hasher.Hash(cmd.Password);

        var userResult = User.Create(cmd.FirstName, cmd.LastName, cmd.Email, passwordHash, role);
        if (userResult.IsFailure)
            throw new InvalidOperationException(userResult.Error);

        var user = userResult.Value!;
        await uow.Users.AddAsync(user, ct);
        await uow.SaveChangesAsync(ct);

        return new RegisterUserResult(user.Id, user.Email.Value, user.FullName);
    }
}
