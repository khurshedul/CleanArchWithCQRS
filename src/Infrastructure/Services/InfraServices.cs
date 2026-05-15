using BC = BCrypt.Net.BCrypt;
using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace CleanArchWithCQRS.Infrastructure.Services;

// ─── Password Hasher ──────────────────────────────────────────────────────────

public class BcryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) =>
        BC.EnhancedHashPassword(password, workFactor: 12);

    public bool Verify(string password, string hash) =>
        BC.EnhancedVerify(password, hash);
}

// ─── Domain Event Dispatcher ──────────────────────────────────────────────────

public class MediatRDomainEventDispatcher(IPublisher publisher) : IDomainEventDispatcher
{
    public async Task DispatchAndClearEvents(
        IEnumerable<AggregateRoot> aggregates, CancellationToken ct)
    {
        foreach (var aggregate in aggregates)
        {
            var events = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in events)
                await publisher.Publish(domainEvent, ct);
        }
    }
}

// ─── Current User (from HttpContext) ─────────────────────────────────────────

public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal =>
        accessor.HttpContext?.User;

    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : null;

    public string? Email   => Principal?.FindFirstValue(ClaimTypes.Email);
    public string? Role    => Principal?.FindFirstValue(ClaimTypes.Role);
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;
}
