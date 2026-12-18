using MessMate.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI
{
    public static class BazarDalRegistration
    {
        public static IServiceCollection AddBazarDal(this IServiceCollection services)
        {
            // M3's slice only: the bazar and deposit repository
            services.AddScoped<IBazarRepository, BazarRepository>();
            return services;
        }
    }
}