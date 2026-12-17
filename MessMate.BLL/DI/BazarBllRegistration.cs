using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI;

public static class BazarBllRegistration
{
    public static IServiceCollection AddBazarBll(this IServiceCollection services)
    {
        // registered by member 3 (bazar + deposits)
        return services;
    }
}
