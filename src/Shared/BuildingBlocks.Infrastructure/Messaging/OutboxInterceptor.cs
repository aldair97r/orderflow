using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OrderFlow.BuildingBlocks.Infrastructure.Messaging;

public sealed class OutboxInterceptor(IIntegrationEventMapper mapper, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
            WriteOutbox(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            WriteOutbox(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void WriteOutbox(DbContext db)
    {
        var aggregates = db.ChangeTracker.Entries<IHasDomainEvents>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToList();

        var now = clock.GetUtcNow();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                foreach (var integrationEvent in mapper.Map(aggregate, domainEvent))
                {
                    var type = integrationEvent.GetType();
                    db.Set<OutboxMessage>().Add(new OutboxMessage
                    {
                        Id = Guid.CreateVersion7(),
                        Type = $"{type.FullName}, {type.Assembly.GetName().Name}",
                        Content = JsonSerializer.Serialize(integrationEvent, type),
                        OccurredAt = now,
                    });
                }
            }

            aggregate.ClearDomainEvents();
        }
    }
}