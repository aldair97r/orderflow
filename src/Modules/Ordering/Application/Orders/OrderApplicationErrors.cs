using OrderFlow.BuildingBlocks;

namespace OrderFlow.Ordering.Application.Orders;

public static class OrderApplicationErrors
{
    public static readonly Error UnknownProduct =
        Error.Validation("Order.UnknownProduct", "Uno o más productos no existen.");

    public static Error NotFound(Guid orderId) =>
        Error.NotFound("Order.NotFound", $"No existe el pedido {orderId}.");
}