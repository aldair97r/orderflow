using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Ordering.Domain.Common;
using OrderFlow.Ordering.Domain.Orders;

namespace OrderFlow.Ordering.Infrastructure.Persistence.Configurations;

internal sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("order_lines");
        builder.HasKey(l => l.Id);

        // Sin ValueGeneratedNever, EF trataría una línea nueva con ID ya asignado como "Modified" y haría UPDATE.
        builder.Property(l => l.Id).HasConversion(id => id.Value, v => new OrderLineId(v)).ValueGeneratedNever();
        builder.Property<OrderId>("OrderId").HasConversion(id => id.Value, v => new OrderId(v));
        builder.Property(l => l.ProductId).HasConversion(id => id.Value, v => new ProductId(v));

        // Money es un value object: se guarda en columnas de la misma tabla, sin tabla propia.
        builder.ComplexProperty(l => l.UnitPrice, money =>
        {
            money.Property(m => m.Amount).HasColumnName("unit_price").HasPrecision(18, 2);
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3).IsFixedLength();
        });

        builder.Ignore(l => l.LineTotal);
    }
}