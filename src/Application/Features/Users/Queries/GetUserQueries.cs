using CleanArchWithCQRS.Application.Common.Behaviors;
using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Application.Common.Models;
using MediatR;

namespace CleanArchWithCQRS.Application.Features.Users.Queries;

// ─── Query (implements ICacheable for automatic caching via pipeline) ──────────

public record GetUserByIdQuery(Guid UserId) : IRequest<UserDto?>, ICacheable
{
    public string CacheKey    => $"users:{UserId}";
    public TimeSpan? CacheExpiry => TimeSpan.FromMinutes(10);
    public bool BypassCache   => false;
}

public record GetAllUsersQuery(int Page = 1, int PageSize = 20) : IRequest<PagedResult<UserDto>>;

// ─── DTOs ─────────────────────────────────────────────────────────────────────

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

// ─── Handlers ─────────────────────────────────────────────────────────────────

public sealed class GetUserByIdQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    public async Task<UserDto?> Handle(GetUserByIdQuery query, CancellationToken ct)
    {
        var user = await uow.Users.GetByIdAsync(query.UserId, ct);
        return user is null ? null : new UserDto(
            user.Id, user.FirstName, user.LastName,
            user.Email.Value, user.Role.ToString(),
            user.IsActive, user.CreatedAt, user.LastLoginAt);
    }
}

public sealed class GetAllUsersQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetAllUsersQuery, PagedResult<UserDto>>
{
    public async Task<PagedResult<UserDto>> Handle(GetAllUsersQuery query, CancellationToken ct)
    {
        var all = await uow.Users.GetAllAsync(ct);
        var total = all.Count();
        var items = all
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDto(
                u.Id, u.FirstName, u.LastName,
                u.Email.Value, u.Role.ToString(),
                u.IsActive, u.CreatedAt, u.LastLoginAt));

        return new PagedResult<UserDto>(items, total, query.Page, query.PageSize);
    }
}
