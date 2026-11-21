using Microsoft.Extensions.DependencyInjection;
using Pubs.Application.Authors;

namespace Pubs.Application;

public static class DependencyInjection
{
    /// <summary>Enregistre tous les use cases de la couche Application.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetAllAuthorsUseCase>();
        services.AddScoped<GetAuthorByIdUseCase>();
        services.AddScoped<CreateAuthorUseCase>();
        services.AddScoped<DeleteAuthorUseCase>();
        return services;
    }
}
