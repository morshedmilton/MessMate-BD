using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI;

public static class AuthMessDalRegistration
{
    public static IServiceCollection AddAuthMessDal(this IServiceCollection services)
    {
        // registered by member 1 (auth + mess)
        return services;
    }
}
