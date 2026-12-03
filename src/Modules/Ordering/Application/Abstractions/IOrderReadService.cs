using OrderFlow.Ordering.Application.Orders;

namespace OrderFlow.Ordering.Application.Abstractions;

public interface IOrderReadService
{
    Task<IReadOnlyList<OrderSummary>> GetCustomerOrdersAsync(Guid customerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderSummary>> GetStoreOrdersAsync(
        Guid storeId, IReadOnlyCollection<string> statuses, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductResponse>> GetProductsAsync(CancellationToken cancellationToken);
}