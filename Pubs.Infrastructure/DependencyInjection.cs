using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pubs.Application.Authors;
using Pubs.Infrastructure.Authors;
using Pubs.Infrastructure.Persistence;

namespace Pubs.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Branche les adaptateurs techniques (Dapper/SQL Server) sur les ports de l'Application.
    /// Pour changer de technologie (EF Core, ADO.NET...), on ne modifie QUE cette méthode.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Pubs")
            ?? throw new InvalidOperationException("ConnectionStrings:Pubs manquante dans la configuration.");

        services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));
        services.AddScoped<IAuthorRepository, DapperAuthorRepository>();
        return services;
    }
}
