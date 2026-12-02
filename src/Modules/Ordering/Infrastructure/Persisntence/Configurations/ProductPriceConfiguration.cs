using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OrderFlow.Ordering.Infrastructure.Persistence.Configurations;

internal sealed class ProductPriceConfiguration : IEntityTypeConfiguration<ProductPrice>
{
    public void Configure(EntityTypeBuilder<ProductPrice> builder)
    {
        builder.ToTable("product_prices");
        builder.HasKey(p => p.ProductId);
        builder.Property(p => p.ProductId).ValueGeneratedNever();
        builder.Property(p => p.Name).HasMaxLength(200);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.Currency).HasMaxLength(3).IsFixedLength();

        // Datos iniciales. En el día 4 los mantendrá al día el evento ProductPriceChanged de Inventory.
        builder.HasData(
            new ProductPrice { ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000001"), Name = "Hamburguesa clásica", Amount = 9.50m, Currency = "EUR" },
            new ProductPrice { ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000002"), Name = "Patatas fritas", Amount = 3.25m, Currency = "EUR" },
            new ProductPrice { ProductId = Guid.Parse("0195a1b2-0000-7000-8000-000000000003"), Name = "Refresco", Amount = 2.00m, Currency = "EUR" });
    }
}