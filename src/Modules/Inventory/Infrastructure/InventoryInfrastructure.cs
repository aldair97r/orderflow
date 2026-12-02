using System.Reflection;

namespace OrderFlow.Inventory.Infrastructure;

public static class InventoryInfrastructure
{
    public static Assembly Assembly => typeof(InventoryInfrastructure).Assembly;
}