namespace CleanArchWithCQRS.Domain.Common;

/// <summary>
/// Aggregate root — the entry point for a DDD aggregate.
/// Only the aggregate root should be fetched from the repository.
/// </summary>
public abstract class AggregateRoot : BaseEntity
{
    // Aggregate roots can add cluster-specific invariants here.
    // Child entities are accessed only through the aggregate root.
}
