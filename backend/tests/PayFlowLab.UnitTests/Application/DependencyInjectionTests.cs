using Microsoft.Extensions.DependencyInjection;
using PayFlowLab.Application;

namespace PayFlowLab.UnitTests.Application;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_ReturnsSameServiceCollectionInstance()
    {
        var services = new ServiceCollection();

        var result = services.AddApplication();

        Assert.Same(services, result);
    }
}
