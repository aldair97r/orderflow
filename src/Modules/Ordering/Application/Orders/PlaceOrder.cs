using FluentValidation;
using MediatR;
using OrderFlow.BuildingBlocks;
using OrderFlow.Ordering.Application.Abstractions;
using OrderFlow.Ordering.Domain.Common;
using OrderFlow.Ordering.Domain.Orders;

namespace OrderFlow.Ordering.Application.Orders;

public sealed record PlaceOrderLine(Guid ProductId, int Quantity);

public sealed record PlaceOrderCommand(Guid CustomerId, Guid StoreId, IReadOnlyList<PlaceOrderLine> Lines)
    : IRequest<Result<Guid>>;

internal sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.StoreId).NotEmpty();
        RuleFor(c => c.Lines).NotEmpty()
            .Must(lines => lines.Count <= Order.MaxLines).WithMessage($"Máximo {Order.MaxLines} líneas.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).InclusiveBetween(OrderLine.MinQuantity, OrderLine.MaxQuantity);
        });
    }
}

internal sealed class PlaceOrderHandler(
    IProductPriceReader prices,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IRequestHandler<PlaceOrderCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        var productIds = command.Lines.Select(l => new ProductId(l.ProductId)).Distinct().ToList();
        var priceList = await prices.GetPricesAsync(productIds, cancellationToken);

        if (productIds.Any(id => !priceList.ContainsKey(id)))
            return OrderApplicationErrors.UnknownProduct;

        var lines = command.Lines
            .Select(l => new NewOrderLine(new ProductId(l.ProductId), priceList[new ProductId(l.ProductId)], l.Quantity))
            .ToList();

        var result = Order.Place(new CustomerId(command.CustomerId), new StoreId(command.StoreId), lines, clock.GetUtcNow());
        if (result.IsFailure)
            return result.Error;

        orders.Add(result.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return result.Value.Id.Value;
    }
}