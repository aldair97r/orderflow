using MediatR;
using OrderFlow.Ordering.Application.Abstractions;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record OrderSummary(
    Guid Id, Guid StoreId, string Status, decimal Total, string Currency, int Items, DateTime CreatedAt);

public sealed record ProductResponse(Guid Id, string Name, decimal Price, string Currency);

public sealed record GetMyOrdersQuery(Guid CustomerId) : IRequest<IReadOnlyList<OrderSummary>>;

public sealed record GetStoreOrdersQuery(Guid StoreId, IReadOnlyCollection<string> Statuses)
    : IRequest<IReadOnlyList<OrderSummary>>;

public sealed record GetProductsQuery : IRequest<IReadOnlyList<ProductResponse>>;

internal sealed class OrderReadHandlers(IOrderReadService reads) :
    IRequestHandler<GetMyOrdersQuery, IReadOnlyList<OrderSummary>>,
    IRequestHandler<GetStoreOrdersQuery, IReadOnlyList<OrderSummary>>,
    IRequestHandler<GetProductsQuery, IReadOnlyList<ProductResponse>>
{
    public Task<IReadOnlyList<OrderSummary>> Handle(GetMyOrdersQuery query, CancellationToken cancellationToken) =>
        reads.GetCustomerOrdersAsync(query.CustomerId, cancellationToken);

    public Task<IReadOnlyList<OrderSummary>> Handle(GetStoreOrdersQuery query, CancellationToken cancellationToken) =>
        reads.GetStoreOrdersAsync(query.StoreId, query.Statuses, cancellationToken);

    public Task<IReadOnlyList<ProductResponse>> Handle(GetProductsQuery query, CancellationToken cancellationToken) =>
        reads.GetProductsAsync(cancellationToken);
}