using CleanArchWithCQRS.Domain.Common;

namespace CleanArchWithCQRS.Domain.Events;

public record UserCreatedEvent(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName) : BaseDomainEvent;

public record UserDeactivatedEvent(Guid UserId) : BaseDomainEvent;

public record UserLoggedInEvent(Guid UserId, DateTime LoginAt) : BaseDomainEvent;
