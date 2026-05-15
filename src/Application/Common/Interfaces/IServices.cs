using CleanArchWithCQRS.Domain.Entities;

namespace CleanArchWithCQRS.Application.Common.Interfaces;

/// <summary>
/// Unit of Work — commits all repository changes atomically.
/// </summary>
public interface IUnitOfWork
{
    IRepository<User> Users { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>
/// Caching abstraction — swap Redis / Memory / NCache without touching Application.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default) where T : class;
    Task RemoveAsync(string key, CancellationToken ct = default);
    Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default);
}

/// <summary>
/// JWT token generation contract.
/// </summary>
public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    Guid? ValidateRefreshToken(string token);
}

/// <summary>
/// Password hashing abstraction.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

/// <summary>
/// Current authenticated user context.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}

/// <summary>
/// Domain event dispatcher.
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAndClearEvents(IEnumerable<Domain.Common.AggregateRoot> aggregates, CancellationToken ct);
}
