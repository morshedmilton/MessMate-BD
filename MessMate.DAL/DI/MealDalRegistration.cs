using MessMate.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI;

public static class MealDalRegistration
{
    public static IServiceCollection AddMealDal(this IServiceCollection services)
    {
        // M2's slice only: the meal repositories live here so no one else edits this file
        services.AddScoped<IMealRepository, MealRepository>();
        services.AddScoped<IMealOffRepository, MealOffRepository>();

        return services;
    }
}
