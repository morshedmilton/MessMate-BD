using AutoMapper;
using MessMate.BLL.Mapper;
using MessMate.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI;

public static class MealBllRegistration
{
    public static IServiceCollection AddMealBll(this IServiceCollection services)
    {
        // M2's slice only: services and the mapping profile for meals
        services.AddScoped<IMealService, MealService>();
        services.AddScoped<IMealOffService, MealOffService>();
        services.AddScoped<Profile, MealProfile>();

        return services;
    }
}
