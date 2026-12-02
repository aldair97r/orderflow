using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Inventory.Domain.Stock;

namespace OrderFlow.Inventory.Infrastructure.Persistence.Configurations;

internal sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    private static readonly Guid Store = Guid.Parse("0195a1b2-0000-7000-8000-0000000000a1");

    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("stock_items", t =>
            t.HasCheckConstraint("ck_stock_items_reserved_within_on_hand", "reserved >= 0 AND reserved <= on_hand"));

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasConversion(id => id.Value, v => new StockItemId(v)).ValueGeneratedNever();
        builder.HasIndex(s => new { s.StoreId, s.ProductId }).IsUnique();

        // Dos pedidos reservando el mismo producto a la vez: el segundo falla y MassTransit lo reintenta.
        builder.Property<uint>("Version").IsRowVersion().HasColumnName("xmin").HasColumnType("xid");

        builder.Ignore(s => s.Available);
        builder.Ignore(s => s.DomainEvents);

        builder.HasData(
            new { Id = new StockItemId(Guid.Parse("0195a1b2-0000-7000-8000-0000000001b1")), StoreId = Store,
                  ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000001"), OnHand = 500, Reserved = 0 },
            new { Id = new StockItemId(Guid.Parse("0195a1b2-0000-7000-8000-0000000001b2")), StoreId = Store,
                  ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000002"), OnHand = 500, Reserved = 0 },
            new { Id = new StockItemId(Guid.Parse("0195a1b2-0000-7000-8000-0000000001b3")), StoreId = Store,
                  ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000003"), OnHand = 3, Reserved = 0 });
    }
}