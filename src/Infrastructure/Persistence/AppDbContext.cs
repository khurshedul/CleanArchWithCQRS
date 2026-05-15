using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Domain.Common;
using CleanArchWithCQRS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CleanArchWithCQRS.Infrastructure.Persistence;

public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IDomainEventDispatcher dispatcher) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Apply all IEntityTypeConfiguration<T> from this assembly
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <summary>
    /// Saves changes and dispatches domain events after commit.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var aggregates = ChangeTracker.Entries<AggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var result = await base.SaveChangesAsync(ct);

        await dispatcher.DispatchAndClearEvents(aggregates, ct);

        return result;
    }
}
