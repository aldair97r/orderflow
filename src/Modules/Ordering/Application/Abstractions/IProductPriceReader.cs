using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Application.Abstractions;

public interface IProductPriceReader
{
    Task<IReadOnlyDictionary<ProductId, Money>> GetPricesAsync(
        IReadOnlyCollection<ProductId> productIds, CancellationToken cancellationToken);
}