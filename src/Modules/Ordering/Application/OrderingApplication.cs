using System.Reflection;

namespace OrderFlow.Ordering.Application;

public static class OrderingApplication
{
    public static Assembly Assembly => typeof(OrderingApplication).Assembly;
}