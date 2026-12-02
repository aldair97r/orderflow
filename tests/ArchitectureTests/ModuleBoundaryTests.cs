using System.Reflection;
using NetArchTest.Rules;

namespace OrderFlow.ArchitectureTests;

public class ModuleBoundaryTests
{
    private static readonly Assembly[] OrderingAssemblies =
    [
        typeof(OrderFlow.Ordering.Domain.Orders.Order).Assembly,
        OrderFlow.Ordering.Application.OrderingApplication.Assembly,
        OrderFlow.Ordering.Infrastructure.OrderingInfrastructure.Assembly,
    ];

    private static readonly Assembly[] InventoryAssemblies =
    [
        typeof(OrderFlow.Inventory.Domain.Stock.StockItem).Assembly,
        OrderFlow.Inventory.Application.InventoryApplication.Assembly,
        OrderFlow.Inventory.Infrastructure.InventoryInfrastructure.Assembly,
    ];

    [Fact]
    public void Ordering_OnlyKnowsInventoryContracts() =>
        AssertNoDependency(OrderingAssemblies,
            "OrderFlow.Inventory.Domain", "OrderFlow.Inventory.Application", "OrderFlow.Inventory.Infrastructure");

    [Fact]
    public void Inventory_OnlyKnowsOrderingContracts() =>
        AssertNoDependency(InventoryAssemblies,
            "OrderFlow.Ordering.Domain", "OrderFlow.Ordering.Application", "OrderFlow.Ordering.Infrastructure");

    private static void AssertNoDependency(Assembly[] assemblies, params string[] forbidden)
    {
        var result = Types.InAssemblies(assemblies).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}