using System.Text.Json;
using FluentAssertions;
using MedSync.Infrastructure.Messaging.Consumers;
using MedSync.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Testcontainers.PostgreSql;
using Xunit;

namespace MedSync.IntegrationTests;

/// <summary>
/// Exercises the consumer pipeline (dedup, retry, dead-letter decision) against a real
/// PostgreSQL inbox table. The RabbitMQ wiring itself is not involved here.
/// </summary>
public class ConsumerIdempotencyTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("postgres:16").Build();
    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        _services = new ServiceCollection()
            .AddDbContext<AppDbContext>(o => o.UseNpgsql(_pg.GetConnectionString()))
            .BuildServiceProvider();

        using var scope = _services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _pg.DisposeAsync();
    }

    [Fact]
    public async Task Same_message_delivered_twice_is_handled_once()
    {
        var consumer = new TestConsumer(_services);
        var body = Body("hello");

        (await consumer.Process(body, "msg-1")).Should().BeTrue();
        (await consumer.Process(body, "msg-1")).Should().BeTrue();   // duplicate: acked, not handled

        consumer.Calls.Should().Be(1);
        (await InboxCount("msg-1")).Should().Be(1);
    }

    [Fact]
    public async Task Different_consumers_each_handle_the_same_message()
    {
        var a = new TestConsumer(_services, queue: "queue.a");
        var b = new TestConsumer(_services, queue: "queue.b");

        await a.Process(Body("x"), "msg-shared");
        await b.Process(Body("x"), "msg-shared");

        a.Calls.Should().Be(1);
        b.Calls.Should().Be(1);
    }

    [Fact]
    public async Task Transient_failure_is_retried_and_then_succeeds()
    {
        var consumer = new TestConsumer(_services, failTimes: 1);

        (await consumer.Process(Body("y"), "msg-2")).Should().BeTrue();

        consumer.Calls.Should().Be(2);
        (await InboxCount("msg-2")).Should().Be(1);
    }

    [Fact]
    public async Task Permanent_failure_is_dead_lettered_and_not_marked_processed()
    {
        var consumer = new TestConsumer(_services, failTimes: int.MaxValue);

        (await consumer.Process(Body("z"), "msg-3")).Should().BeFalse();   // false => nack => DLQ

        consumer.Calls.Should().Be(TestConsumer.Attempts);
        (await InboxCount("msg-3")).Should().Be(0);                        // a replay from the DLQ will be handled
    }

    [Fact]
    public async Task Malformed_message_is_dead_lettered_without_calling_the_handler()
    {
        var consumer = new TestConsumer(_services);

        (await consumer.Process("not json"u8.ToArray(), "msg-4")).Should().BeFalse();

        consumer.Calls.Should().Be(0);
    }

    private static byte[] Body(string text) => JsonSerializer.SerializeToUtf8Bytes(new TestEvent(text));

    private async Task<int> InboxCount(string messageId)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.ProcessedMessages.CountAsync(p => p.MessageId == messageId);
    }

    public record TestEvent(string Text);

    private sealed class TestConsumer(IServiceProvider services, string queue = "test.queue", int failTimes = 0)
        : RabbitMqConsumerBase<TestEvent>(new ConnectionFactory(),
            services.GetRequiredService<IServiceScopeFactory>(), NullLogger.Instance)
    {
        public const int Attempts = MaxAttempts;
        public int Calls { get; private set; }

        protected override string QueueName => queue;
        protected override string RoutingKey => queue;

        public Task<bool> Process(byte[] body, string messageId) => ProcessAsync(body, messageId, default);

        protected override Task HandleAsync(TestEvent message, IServiceScope scope, CancellationToken ct)
        {
            Calls++;
            if (Calls <= failTimes) throw new InvalidOperationException("simulated failure");
            return Task.CompletedTask;
        }
    }
}
