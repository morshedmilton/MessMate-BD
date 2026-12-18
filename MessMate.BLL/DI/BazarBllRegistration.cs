using MessMate.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI
{
    public static class BazarBllRegistration
    {
        public static IServiceCollection AddBazarBll(this IServiceCollection services)
        {
            // M3's slice only: the bazar and deposit services
            services.AddScoped<IBazarService, BazarService>();
            services.AddScoped<IDepositService, DepositService>();
            return services;
        }
    }
}