using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pubs.Application.Authors;
using Pubs.Infrastructure;
using Pubs.Infrastructure.Authors;

namespace Pubs.Tests.Infrastructure;

/// <summary>Le câblage DI de la couche Infrastructure (pas besoin de base : on ne fait que résoudre).</summary>
public class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_registers_the_Dapper_repository()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Pubs"] = "Server=x;Database=pubs" })
            .Build();

        using var provider = new ServiceCollection().AddInfrastructure(config).BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<DapperAuthorRepository>(scope.ServiceProvider.GetRequiredService<IAuthorRepository>());
    }

    [Fact]
    public void AddInfrastructure_without_connection_string_fails_fast()
    {
        var emptyConfig = new ConfigurationBuilder().Build();

        var ex = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInfrastructure(emptyConfig));
        Assert.Contains("ConnectionStrings:Pubs", ex.Message);
    }
}
