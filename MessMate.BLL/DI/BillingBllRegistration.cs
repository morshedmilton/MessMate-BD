using MessMate.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI
{
    public static class BillingBllRegistration
    {
        public static IServiceCollection AddBillingBll(
            this IServiceCollection services)
        {
            // Register Member 4 business services.
            services.AddScoped<IUtilityBillService, UtilityBillService>();
            services.AddScoped<IStatementService, StatementService>();

            return services;
        }
    }
}