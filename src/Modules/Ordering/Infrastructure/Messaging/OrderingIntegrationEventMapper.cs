using OrderFlow.BuildingBlocks;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Ordering.Contracts;
using OrderFlow.Ordering.Domain.Orders;

namespace OrderFlow.Ordering.Infrastructure.Messaging;

internal sealed class OrderingIntegrationEventMapper : IIntegrationEventMapper
{
    public IEnumerable<object> Map(IHasDomainEvents aggregate, IDomainEvent domainEvent) => domainEvent switch
    {
        OrderPlaced e => new object[]
        {
            new OrderPlacedIntegrationEvent(
                e.OrderId.Value, e.StoreId.Value,
                [.. e.Lines.Select(l => new OrderLineItem(l.ProductId.Value, l.Quantity))],
                e.OccurredAt),
        },
        OrderCancelled e when aggregate is Order order => new object[]
        {
            new OrderCancelledIntegrationEvent(
                e.OrderId.Value, order.StoreId.Value, e.StockWasReserved,
                [.. order.Lines.Select(l => new OrderLineItem(l.ProductId.Value, l.Quantity))],
                e.OccurredAt),
        },
        OrderStatusChanged e when aggregate is Order order => new object[]
        {
            new OrderStatusChangedIntegrationEvent(
                e.OrderId.Value, order.CustomerId.Value, order.StoreId.Value,
                e.From.ToString(), e.To.ToString(), e.OccurredAt),
        },
        _ => Array.Empty<object>(),
    };
}