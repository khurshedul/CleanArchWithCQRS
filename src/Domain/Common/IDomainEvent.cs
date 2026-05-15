using MediatR;

namespace CleanArchWithCQRS.Domain.Common;

/// <summary>
/// Marker interface for domain events. Implements MediatR INotification
/// so they can be dispatched through the MediatR pipeline.
/// </summary>
public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

public abstract record BaseDomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
