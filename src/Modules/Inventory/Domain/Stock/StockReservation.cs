using OrderFlow.BuildingBlocks;

namespace OrderFlow.Inventory.Domain.Stock;

public enum ReservationStatus { Reserved, Failed, Released, CancelledBeforeReservation }

public sealed record StockReserved(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record StockReservationFailed(Guid OrderId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record StockReleased(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed class StockReservation : AggregateRoot<StockReservationId>
{
    private StockReservation() : base(default) { } // EF Core

    private StockReservation(Guid orderId, Guid storeId, ReservationStatus status, string? failureReason, DateTimeOffset now)
        : base(StockReservationId.New())
    {
        OrderId = orderId;
        StoreId = storeId;
        Status = status;
        FailureReason = failureReason;
        CreatedAt = now;
    }

    public Guid OrderId { get; private set; }
    public Guid StoreId { get; private set; }
    public ReservationStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReleasedAt { get; private set; }

    public static StockReservation Succeeded(Guid orderId, Guid storeId, DateTimeOffset now)
    {
        var reservation = new StockReservation(orderId, storeId, ReservationStatus.Reserved, null, now);
        reservation.Raise(new StockReserved(orderId, now));
        return reservation;
    }

    public static StockReservation Failed(Guid orderId, Guid storeId, string reason, DateTimeOffset now)
    {
        var reservation = new StockReservation(orderId, storeId, ReservationStatus.Failed, reason, now);
        reservation.Raise(new StockReservationFailed(orderId, reason, now));
        return reservation;
    }

    // El pedido se canceló antes de que Inventory procesara OrderPlaced: deja constancia para no reservar después.
    public static StockReservation Tombstone(Guid orderId, Guid storeId, DateTimeOffset now) =>
        new(orderId, storeId, ReservationStatus.CancelledBeforeReservation, null, now);

    public Result Release(DateTimeOffset now)
    {
        if (Status != ReservationStatus.Reserved)
            return StockErrors.ReservationNotActive;

        Status = ReservationStatus.Released;
        ReleasedAt = now;
        Raise(new StockReleased(OrderId, now));
        return Result.Success();
    }
}