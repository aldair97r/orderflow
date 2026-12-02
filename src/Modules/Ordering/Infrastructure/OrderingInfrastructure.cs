using System.Reflection;

namespace OrderFlow.Ordering.Infrastructure;

public static class OrderingInfrastructure
{
    public static Assembly Assembly => typeof(OrderingInfrastructure).Assembly;
}