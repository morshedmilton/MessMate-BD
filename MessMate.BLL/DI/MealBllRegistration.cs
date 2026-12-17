using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI;

public static class MealBllRegistration
{
    public static IServiceCollection AddMealBll(this IServiceCollection services)
    {
        // registered by member 2 (meals)
        return services;
    }
}
