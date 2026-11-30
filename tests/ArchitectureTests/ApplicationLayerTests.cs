using NetArchTest.Rules;
using OrderFlow.Ordering.Application;

namespace OrderFlow.ArchitectureTests;

public class ApplicationLayerTests
{
    [Fact]
    public void OrderingApplication_DoesNotDependOn_InfrastructureOrFrameworks()
    {
        var result = Types.InAssembly(OrderingApplication.Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("OrderFlow.Ordering.Infrastructure", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}