using Dapper;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Application.Orders;

namespace OrderFlow.Ordering.Infrastructure.Persistence;

// Lado de lectura (CQRS): SQL directo con Dapper, sin agregados ni change tracking.
internal sealed class OrderReadService(OrderingDbContext db) : IOrderReadService
{
    public async Task<IReadOnlyList<OrderSummary>> GetCustomerOrdersAsync(Guid customerId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT o.id AS Id, o.store_id AS StoreId, o.status AS Status,
                   SUM(l.unit_price * l.quantity) AS Total, MIN(l.currency) AS Currency,
                   SUM(l.quantity)::int AS Items, o.created_at AS CreatedAt
            FROM ordering.orders o
            JOIN ordering.order_lines l ON l.order_id = o.id
            WHERE o.customer_id = @CustomerId
            GROUP BY o.id
            ORDER BY o.created_at DESC
            LIMIT 50
            """;

        var rows = await db.Database.GetDbConnection().QueryAsync<OrderSummary>(
            new CommandDefinition(sql, new { CustomerId = customerId }, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<OrderSummary>> GetStoreOrdersAsync(
        Guid storeId, IReadOnlyCollection<string> statuses, CancellationToken cancellationToken)
    {
        // Orden ascendente: la cocina atiende primero los más antiguos. Usa el índice (store_id, status).
        const string sql = """
            SELECT o.id AS Id, o.store_id AS StoreId, o.status AS Status,
                   SUM(l.unit_price * l.quantity) AS Total, MIN(l.currency) AS Currency,
                   SUM(l.quantity)::int AS Items, o.created_at AS CreatedAt
            FROM ordering.orders o
            JOIN ordering.order_lines l ON l.order_id = o.id
            WHERE o.store_id = @StoreId AND o.status = ANY(@Statuses)
            GROUP BY o.id
            ORDER BY o.created_at
            LIMIT 200
            """;

        var rows = await db.Database.GetDbConnection().QueryAsync<OrderSummary>(
            new CommandDefinition(sql, new { StoreId = storeId, Statuses = statuses.ToArray() }, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<ProductResponse>> GetProductsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT product_id AS Id, name AS Name, amount AS Price, currency AS Currency
            FROM ordering.product_prices
            ORDER BY name
            """;

        var rows = await db.Database.GetDbConnection().QueryAsync<ProductResponse>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.AsList();
    }
}