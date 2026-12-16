using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI;

public static class BillingDalRegistration
{
    public static IServiceCollection AddBillingDal(this IServiceCollection services)
    {
        // registered by member 4 (bills + statements)
        return services;
    }
}
