using MassTransit;
using StackExchange.Redis;

namespace OrderFlow.Api.Realtime;

public static class RealtimeExtensions
{
    public static IServiceCollection AddRealtime(this IServiceCollection services, string redis, string rabbitMq)
    {
        // Backplane: un mensaje enviado desde una réplica llega a los clientes de todas.
        services.AddSignalR()
            .AddStackExchangeRedis(redis, o => o.Configuration.ChannelPrefix = RedisChannel.Literal("orderflow"));

        services.AddMassTransit(x =>
        {
            x.SetKebabCaseEndpointNameFormatter();
            x.AddConsumer<PushOrderPlacedConsumer>();
            x.AddConsumer<PushOrderStatusChangedConsumer>();

            // Por defecto MassTransit se añade al check "ready". Lo quitamos: si RabbitMQ cae,
            // la API debe seguir aceptando pedidos (el outbox los guarda) y no salir del balanceador.
            x.ConfigureHealthCheckOptions(o =>
            {
                o.Tags.Clear();
                o.Tags.Add("messaging");
            });

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(new Uri(rabbitMq), _ => { });
                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}