using Hangfire;
using Hangfire.PostgreSql;
using MedSync.Domain.Interfaces;
using MedSync.Infrastructure.Caching;
using MedSync.Infrastructure.Jobs;
using MedSync.Infrastructure.Messaging;
using MedSync.Infrastructure.Messaging.Consumers;
using MedSync.Infrastructure.Persistence;
using MedSync.Infrastructure.Persistence.Repositories;
using MedSync.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using StackExchange.Redis;

namespace MedSync.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("DefaultConnection")));

        var redisConnection = config["Redis:ConnectionString"]
            ?? throw new InvalidOperationException("Redis:ConnectionString is not configured.");
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
        services.AddScoped<ICacheService, RedisCacheService>();

        services.AddSingleton(_ => new ConnectionFactory
        {
            HostName = config["RabbitMQ:Host"] ?? "localhost",
            Port = int.Parse(config["RabbitMQ:Port"] ?? "5672"),
            UserName = config["RabbitMQ:Username"] ?? "guest",
            Password = config["RabbitMQ:Password"] ?? "guest"
        });
        services.AddScoped<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddHostedService<NotificationConsumer>();
        services.AddHostedService<WaitlistConsumer>();

        var connectionString = config.GetConnectionString("DefaultConnection")!;
        services.AddHangfire(h => h.UsePostgreSqlStorage(o => o.UseNpgsqlConnection(connectionString)));
        services.AddHangfireServer();
        services.AddScoped<OutboxProcessorJob>();
        services.AddScoped<ReminderJob>();
        services.AddScoped<SlotReleaseJob>();
        services.AddScoped<NoShowDetectionJob>();

        services.AddScoped<INotificationService, ConsoleNotificationService>();
        services.AddScoped<IQueueNotifier, NullQueueNotifier>();
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();

        return services;
    }
}
