using CleanArchWithCQRS.Application.Common.Interfaces;
using CleanArchWithCQRS.Infrastructure.Authentication;
using CleanArchWithCQRS.Infrastructure.Caching;
using CleanArchWithCQRS.Infrastructure.Persistence;
using CleanArchWithCQRS.Infrastructure.Persistence.Repositories;
using CleanArchWithCQRS.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using System.Text;

namespace CleanArchWithCQRS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        // ── EF Core ────────────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseSqlServer(
                config.GetConnectionString("DefaultConnection"),
                sql => sql.EnableRetryOnFailure(3)));

        // ── Repositories / UoW ────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Redis Cache ───────────────────────────────────────────────────────
        var redisConn = config.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(redisConn));

        services.AddStackExchangeRedisCache(opts => opts.Configuration = redisConn);
        services.AddScoped<ICacheService, RedisCacheService>();

        // ── Authentication ────────────────────────────────────────────────────
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();

        var jwt = config.GetRequiredSection("JwtSettings").Get<JwtSettings>()!;
        services
            .AddAuthentication(opts =>
            {
                opts.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                opts.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(opts =>
            {
                opts.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey         = new SymmetricSecurityKey(
                                                 Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ValidateIssuer           = true,
                    ValidIssuer              = jwt.Issuer,
                    ValidateAudience         = true,
                    ValidAudience            = jwt.Audience,
                    ValidateLifetime         = true,
                    ClockSkew                = TimeSpan.Zero,
                };
                // Support JWT from WebSocket / SignalR query string
                opts.Events = new JwtBearerEvents
                {
                    OnMessageReceived = ctx =>
                    {
                        var token = ctx.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token))
                            ctx.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });

        // ── Services ──────────────────────────────────────────────────────────
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUserService>();
        services.AddScoped<IDomainEventDispatcher, MediatRDomainEventDispatcher>();

        return services;
    }
}
