using OrderFlow.BuildingBlocks;

namespace OrderFlow.Inventory.Domain.Stock;

public static class StockErrors
{
    public static readonly Error NegativeOnHand =
        Error.Validation("Stock.NegativeOnHand", "El stock inicial no puede ser negativo.");

    public static readonly Error InvalidQuantity =
        Error.Validation("Stock.InvalidQuantity", "La cantidad debe ser mayor que 0.");

    public static readonly Error Insufficient =
        Error.Conflict("Stock.Insufficient", "No hay stock suficiente.");

    public static readonly Error InvalidRelease =
        Error.Conflict("Stock.InvalidRelease", "No se puede liberar más de lo reservado.");

    public static readonly Error ReservationNotActive =
        Error.Conflict("Reservation.NotActive", "La reserva no está activa.");
}