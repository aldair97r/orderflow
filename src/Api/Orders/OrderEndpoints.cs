using System.Security.Claims;
using MediatR;
using OrderFlow.Api.Auth;
using OrderFlow.Api.Common;
using OrderFlow.Ordering.Application.Orders;

namespace OrderFlow.Api.Orders;

public sealed record PlaceOrderLineRequest(Guid ProductId, int Quantity);
public sealed record PlaceOrderRequest(Guid StoreId, IReadOnlyList<PlaceOrderLineRequest> Lines);
public sealed record PlaceOrderResponse(Guid OrderId);

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var customer = app.MapGroup("/api/v1/orders").WithTags("Orders").RequireAuthorization(Roles.Customer);
        customer.MapPost("/", PlaceOrder).AddEndpointFilter<IdempotencyFilter<PlaceOrderRequest>>();
        customer.MapGet("/{id:guid}", GetOrder);
        customer.MapPost("/{id:guid}/cancel", CancelOrder);

        var store = app.MapGroup("/api/v1/store/orders").WithTags("Store").RequireAuthorization(Roles.StoreManager);
        store.MapPost("/{id:guid}/start-preparation", (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Advance(id, OrderAction.StartPreparation, user, sender, ct));
        store.MapPost("/{id:guid}/mark-ready", (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Advance(id, OrderAction.MarkReady, user, sender, ct));
        store.MapPost("/{id:guid}/complete-pickup", (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Advance(id, OrderAction.CompletePickup, user, sender, ct));

        customer.MapGet("/", GetMyOrders);
        store.MapGet("/", GetStoreOrders);
        app.MapGet("/api/v1/products", GetProducts).WithTags("Catalog").RequireAuthorization();

        return app;
    }

    private static async Task<IResult> PlaceOrder(
        PlaceOrderRequest request, ClaimsPrincipal user, ISender sender, CancellationToken ct)
    {
        var command = new PlaceOrderCommand(
            user.GetUserId(),
            request.StoreId,
            [.. (request.Lines ?? []).Select(l => new PlaceOrderLine(l.ProductId, l.Quantity))]);

        var result = await sender.Send(command, ct);

        return result.IsSuccess
            ? Results.Created($"/api/v1/orders/{result.Value}", new PlaceOrderResponse(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<IResult> GetOrder(Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new GetOrderQuery(id, user.GetUserId()), ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> CancelOrder(Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new CancelOrderCommand(id, user.GetUserId()), ct);
        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }

    private static async Task<IResult> Advance(
        Guid id, OrderAction action, ClaimsPrincipal user, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new AdvanceOrderCommand(id, user.GetStoreId(), action), ct);
        return result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();
    }

    private static readonly string[] ActiveStatuses = ["Pending", "Confirmed", "Preparing", "ReadyForPickup"];

    private static async Task<IResult> GetMyOrders(ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        Results.Ok(await sender.Send(new GetMyOrdersQuery(user.GetUserId()), ct));

    private static async Task<IResult> GetStoreOrders(
        string[]? status, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        Results.Ok(await sender.Send(
            new GetStoreOrdersQuery(user.GetStoreId(), status is { Length: > 0 } ? status : ActiveStatuses), ct));

    private static async Task<IResult> GetProducts(ISender sender, CancellationToken ct) =>
        Results.Ok(await sender.Send(new GetProductsQuery(), ct));
}