using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record OrderLineResponse(Guid ProductId, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderResponse(
    Guid Id, Guid StoreId, string Status, decimal Total, string Currency,
    DateTimeOffset CreatedAt, string? RejectionReason, IReadOnlyList<OrderLineResponse> Lines);

public sealed record GetOrderQuery(Guid OrderId, Guid CustomerId) : IRequest<Result<OrderResponse>>;

internal sealed class GetOrderHandler(IOrderRepository orders) : IRequestHandler<GetOrderQuery, Result<OrderResponse>>
{
    public async Task<Result<OrderResponse>> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(new OrderId(query.OrderId), cancellationToken);
        if (order is null || order.CustomerId != new CustomerId(query.CustomerId))
            return OrderApplicationErrors.NotFound(query.OrderId);

        return new OrderResponse(
            order.Id.Value, order.StoreId.Value, order.Status.ToString(),
            order.Total.Amount, order.Total.Currency, order.CreatedAt, order.RejectionReason,
            [.. order.Lines.Select(l => new OrderLineResponse(l.ProductId.Value, l.UnitPrice.Amount, l.Quantity, l.LineTotal.Amount))]);
    }
}