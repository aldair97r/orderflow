namespace OrderFlow.Ordering.Contracts;

public sealed record OrderLineItem(Guid ProductId, int Quantity);

public sealed record OrderPlacedIntegrationEvent(
    Guid OrderId, Guid StoreId, IReadOnlyList<OrderLineItem> Lines, DateTimeOffset OccurredAt);

public sealed record OrderCancelledIntegrationEvent(
    Guid OrderId, Guid StoreId, bool StockWasReserved, IReadOnlyList<OrderLineItem> Lines, DateTimeOffset OccurredAt);

public sealed record OrderStatusChangedIntegrationEvent(
    Guid OrderId, Guid CustomerId, Guid StoreId, string FromStatus, string ToStatus, DateTimeOffset OccurredAt);