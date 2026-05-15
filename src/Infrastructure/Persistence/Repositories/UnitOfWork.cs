using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Domain.Entities;

namespace CleanArchWithCQRS.Infrastructure.Persistence.Repositories;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public IRepository<User> Users { get; } = new EfRepository<User>(db);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
