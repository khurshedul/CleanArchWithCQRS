using CleanArchWithCQRS.Application.Common.Interfaces;
using FluentValidation;
using MediatR;

namespace CleanArchWithCQRS.Application.Features.Users.Commands;

// ─── Command ─────────────────────────────────────────────────────────────────

public record LoginCommand(string Email, string Password) : IRequest<LoginResult>;

public record LoginResult(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    Guid UserId,
    string FullName,
    string Role);

// ─── Validator ────────────────────────────────────────────────────────────────

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

// ─── Handler ──────────────────────────────────────────────────────────────────

public sealed class LoginCommandHandler(
    IUnitOfWork uow,
    IPasswordHasher hasher,
    ITokenService tokenService) : IRequestHandler<LoginCommand, LoginResult>
{
    public async Task<LoginResult> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var users = await uow.Users.FindAsync(
            u => u.Email.Value == cmd.Email.ToLowerInvariant(), ct);

        var user = users.FirstOrDefault()
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Account is deactivated.");

        if (!hasher.Verify(cmd.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        var accessToken  = tokenService.GenerateAccessToken(user);
        var refreshToken = tokenService.GenerateRefreshToken();
        var expiry       = DateTime.UtcNow.AddMinutes(15);

        user.SetRefreshToken(refreshToken, DateTime.UtcNow.AddDays(7));
        user.RecordLogin();
        await uow.SaveChangesAsync(ct);

        return new LoginResult(accessToken, refreshToken, expiry, user.Id, user.FullName, user.Role.ToString());
    }
}
