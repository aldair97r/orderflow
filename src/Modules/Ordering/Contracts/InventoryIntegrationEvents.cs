namespace OrderFlow.Inventory.Contracts;

public sealed record StockReservedIntegrationEvent(Guid OrderId, DateTimeOffset OccurredAt);

public sealed record StockReservationFailedIntegrationEvent(Guid OrderId, string Reason, DateTimeOffset OccurredAt);