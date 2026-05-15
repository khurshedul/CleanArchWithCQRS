using CleanArchWithCQRS.Domain.Common;
using CleanArchWithCQRS.Domain.Events;
using CleanArchWithCQRS.Domain.ValueObjects;

namespace CleanArchWithCQRS.Domain.Entities;

/// <summary>
/// User aggregate root. Enforces all business invariants around a user.
/// </summary>
public class User : AggregateRoot
{
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public RefreshToken? ActiveRefreshToken { get; private set; }

    // EF Core requires a parameterless constructor
    private User() { }

    private User(string firstName, string lastName, Email email, string passwordHash, UserRole role)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;

        RaiseDomainEvent(new UserCreatedEvent(Id, email.Value, firstName, lastName));
    }

    public static Result<User> Create(
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        UserRole role = UserRole.User)
    {
        if (string.IsNullOrWhiteSpace(firstName)) return Result<User>.Failure("First name is required.");
        if (string.IsNullOrWhiteSpace(lastName))  return Result<User>.Failure("Last name is required.");

        var emailResult = Email.Create(email);
        if (emailResult.IsFailure) return Result<User>.Failure(emailResult.Error);

        return Result<User>.Success(new User(firstName, lastName, emailResult.Value!, passwordHash, role));
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void SetRefreshToken(string token, DateTime expiry)
    {
        ActiveRefreshToken = new RefreshToken(token, expiry);
        SetUpdatedAt();
    }

    public void Deactivate()
    {
        IsActive = false;
        SetUpdatedAt();
        RaiseDomainEvent(new UserDeactivatedEvent(Id));
    }

    public string FullName => $"{FirstName} {LastName}";
}

public enum UserRole { User, Admin, SuperAdmin }

public record RefreshToken(string Token, DateTime ExpiresAt)
{
    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}
