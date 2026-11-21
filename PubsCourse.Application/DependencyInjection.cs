using PubsCourse.Application.Authors;
using Microsoft.Extensions.DependencyInjection;

namespace PubsCourse.Application
{
    public static class DependencyInjection
    {
        /// <summary>Enregistre tous les use cases de la couche Application.</summary>
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<GetAllAuthorsUseCase>();
            return services;
        }
    }
}
