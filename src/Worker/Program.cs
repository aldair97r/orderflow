using FluentValidation;
using MassTransit;
using OrderFlow.BuildingBlocks.Application;
using OrderFlow.BuildingBlocks.Infrastructure.Messaging;
using OrderFlow.Inventory.Application;
using OrderFlow.Inventory.Infrastructure;
using OrderFlow.Inventory.Infrastructure.Persistence;
using OrderFlow.Ordering.Application;
using OrderFlow.Ordering.Infrastructure;
using OrderFlow.Ordering.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(args);

var postgres = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:Postgres.");
var rabbitMq = builder.Configuration.GetConnectionString("RabbitMq")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:RabbitMq.");

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(OrderingApplication.Assembly, InventoryApplication.Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblies(
    [OrderingApplication.Assembly, InventoryApplication.Assembly], includeInternalTypes: true);

builder.Services.AddOrderingInfrastructure(postgres);
builder.Services.AddInventoryInfrastructure(postgres);

builder.Services.AddMassTransit(x =>
{
    // Colas con nombre descriptivo: reserve-stock-on-order-placed, confirm-order-on-stock-reserved...
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumers(OrderingInfrastructure.Assembly, InventoryInfrastructure.Assembly);

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(new Uri(rabbitMq), _ => { });
        cfg.UseMessageRetry(r => r.Exponential(5,
            TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(500)));
        cfg.ConfigureEndpoints(context);
    });
});
builder.Services.AddOptions<MassTransitHostOptions>().Configure(o => o.WaitUntilStarted = true);

// Se registran después de MassTransit para que el bus ya esté arrancado cuando empiecen a publicar.
builder.Services.AddHostedService<OutboxProcessor<OrderingDbContext>>();
builder.Services.AddHostedService<OutboxProcessor<InventoryDbContext>>();

var host = builder.Build();
await host.RunAsync();