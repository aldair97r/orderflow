namespace OrderFlow.Ordering.Infrastructure.Persistence;

internal sealed class ProductPrice
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
}