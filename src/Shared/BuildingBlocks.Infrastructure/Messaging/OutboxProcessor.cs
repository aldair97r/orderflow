using System.Text.Json;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public sealed class OutboxProcessor<TDbContext>(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<OutboxProcessor<TDbContext>> logger) : BackgroundService
    where TDbContext : DbContext
{
    private const int BatchSize = 50;
    private const int MaxAttempts = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1), clock);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                while (await ProcessBatchAsync(stoppingToken) == BatchSize) { }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error procesando el outbox de {Context}", typeof(TDbContext).Name);
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        // El nombre de la tabla sale del modelo (no de un input externo). El id es UUIDv7: ordenar por id es ordenar por tiempo.
        var table = db.Model.FindEntityType(typeof(OutboxMessage))!.GetSchemaQualifiedTableName();
        var sql = $"SELECT * FROM {table} WHERE processed_at IS NULL AND attempts < {MaxAttempts} " +
                  $"ORDER BY id LIMIT {BatchSize} FOR UPDATE SKIP LOCKED";

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var messages = await db.Set<OutboxMessage>().FromSqlRaw(sql).ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var type = Type.GetType(message.Type)
                    ?? throw new InvalidOperationException($"Tipo desconocido: {message.Type}");
                var payload = JsonSerializer.Deserialize(message.Content, type)
                    ?? throw new InvalidOperationException("Mensaje vacío.");

                await publisher.Publish(payload, type, ctx => ctx.MessageId = message.Id, cancellationToken);
                message.ProcessedAt = clock.GetUtcNow();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                message.Error = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                logger.LogWarning(ex, "No se pudo publicar el mensaje {MessageId} del outbox", message.Id);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages.Count;
    }
}