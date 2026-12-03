using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrderFlow.Api.Auth;

namespace OrderFlow.Api.Realtime;

public sealed record OrderChangedNotification(Guid OrderId, Guid StoreId, string Status, DateTimeOffset OccurredAt);

public interface IOrderClient
{
    Task OrderChanged(OrderChangedNotification notification);
}

public static class OrderHubGroups
{
    public static string Customer(Guid customerId) => $"customer:{customerId}";
    public static string Store(Guid storeId) => $"store:{storeId}";
}

[Authorize]
public sealed class OrderHub : Hub<IOrderClient>
{
    public override async Task OnConnectedAsync()
    {
        var user = Context.User ?? throw new HubException("Usuario no autenticado.");

        if (user.IsInRole(Roles.Customer))
            await Groups.AddToGroupAsync(Context.ConnectionId, OrderHubGroups.Customer(user.GetUserId()));

        if (user.IsInRole(Roles.StoreManager))
            await Groups.AddToGroupAsync(Context.ConnectionId, OrderHubGroups.Store(user.GetStoreId()));

        await base.OnConnectedAsync();
    }
}