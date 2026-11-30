using Microsoft.EntityFrameworkCore;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;

namespace OrderFlow.Ordering.Infrastructure.Persistence;

internal sealed class ProductPriceReader(OrderingDbContext db) : IProductPriceReader
{
    public async Task<IReadOnlyDictionary<ProductId, Money>> GetPricesAsync(
        IReadOnlyCollection<ProductId> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.Select(p => p.Value).ToList();

        var rows = await db.ProductPrices.AsNoTracking()
            .Where(p => ids.Contains(p.ProductId))
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => new ProductId(r.ProductId), r => Money.Create(r.Amount, r.Currency).Value);
    }
}