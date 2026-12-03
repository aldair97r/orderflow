using MassTransit;
using Microsoft.AspNetCore.SignalR;
using OrderFlow.Ordering.Contracts;

namespace OrderFlow.Api.Realtime;

public sealed class PushOrderPlacedConsumer(IHubContext<OrderHub, IOrderClient> hub)
    : IConsumer<OrderPlacedIntegrationEvent>
{
    public Task Consume(ConsumeContext<OrderPlacedIntegrationEvent> context)
    {
        var m = context.Message;
        return hub.Clients.Group(OrderHubGroups.Store(m.StoreId))
            .OrderChanged(new OrderChangedNotification(m.OrderId, m.StoreId, "Pending", m.OccurredAt));
    }
}

public sealed class PushOrderStatusChangedConsumer(IHubContext<OrderHub, IOrderClient> hub)
    : IConsumer<OrderStatusChangedIntegrationEvent>
{
    public Task Consume(ConsumeContext<OrderStatusChangedIntegrationEvent> context)
    {
        var m = context.Message;
        return hub.Clients.Groups(OrderHubGroups.Customer(m.CustomerId), OrderHubGroups.Store(m.StoreId))
            .OrderChanged(new OrderChangedNotification(m.OrderId, m.StoreId, m.ToStatus, m.OccurredAt));
    }
}