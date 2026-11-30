using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderFlow.Ordering.Domain.Common;
using OrderFlow.Ordering.Domain.Orders;

namespace OrderFlow.Ordering.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        // El ID lo genera el dominio (UUIDv7), no la BD.
        builder.Property(o => o.Id).HasConversion(id => id.Value, v => new OrderId(v)).ValueGeneratedNever();
        builder.Property(o => o.CustomerId).HasConversion(id => id.Value, v => new CustomerId(v));
        builder.Property(o => o.StoreId).HasConversion(id => id.Value, v => new StoreId(v));
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(o => o.RejectionReason).HasMaxLength(500);

        // Concurrencia optimista con la columna de sistema xmin de PostgreSQL:
        // si dos personas cambian el mismo pedido a la vez, la segunda recibe 409.
        builder.Property<uint>("Version").IsRowVersion().HasColumnName("xmin").HasColumnType("xid");

        builder.HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field); // usa _lines

        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => new { o.StoreId, o.Status }); // el panel de tienda filtra por esto

        builder.Ignore(o => o.Total);        // se calcula, no se guarda
        builder.Ignore(o => o.DomainEvents); // irán al outbox en el día 4
    }
}