using MessMate.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI
{
    public static class BillingDalRegistration
    {
        public static IServiceCollection AddBillingDal(
            this IServiceCollection services)
        {
            // Register Member 4 repositories.
            services.AddScoped<IUtilityBillRepository, UtilityBillRepository>();
            services.AddScoped<IStatementRepository, StatementRepository>();

            return services;
        }
    }
}