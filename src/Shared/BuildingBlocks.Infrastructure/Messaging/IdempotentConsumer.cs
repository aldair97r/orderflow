using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public abstract class IdempotentConsumer<TMessage, TDbContext>(TDbContext db, TimeProvider clock) : IConsumer<TMessage>
    where TMessage : class
    where TDbContext : DbContext
{
    public async Task Consume(ConsumeContext<TMessage> context)
    {
        var messageId = context.MessageId ?? throw new InvalidOperationException("El mensaje no tiene MessageId.");
        var consumer = GetType().Name;
        var cancellationToken = context.CancellationToken;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var alreadyProcessed = await db.Set<InboxMessage>()
                .AnyAsync(m => m.MessageId == messageId && m.Consumer == consumer, cancellationToken);
            if (alreadyProcessed)
                return;

            await HandleAsync(context.Message, cancellationToken);

            db.Set<InboxMessage>().Add(new InboxMessage
            {
                MessageId = messageId,
                Consumer = consumer,
                ProcessedAt = clock.GetUtcNow(),
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            db.ChangeTracker.Clear(); // el reintento empieza sin entidades a medio modificar
            throw;
        }
    }

    protected abstract Task HandleAsync(TMessage message, CancellationToken cancellationToken);
}