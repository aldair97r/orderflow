using Microsoft.EntityFrameworkCore;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Orders;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;

namespace OrderFlow.Ordering.Infrastructure.Persistence;

public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options), IUnitOfWork
{
    public const string Schema = "ordering";

    public DbSet<Order> Orders => Set<Order>();
    internal DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderingDbContext).Assembly);
        modelBuilder.AddOutboxAndInbox();
    }
}