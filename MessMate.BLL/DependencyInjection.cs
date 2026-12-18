using MessMate.BLL.DI;
using MessMate.DAL;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL;

public static class DependencyInjection
{
    public static IServiceCollection AddBll(this IServiceCollection services, string connectionString, string databaseProvider = "SqlServer")
    {
        // The BLL needs the database, so DAL is registered first.
        services.AddDal(connectionString, databaseProvider);

        services.AddAuthMessBll();
        services.AddMealBll();
        services.AddBazarBll();
        services.AddBillingBll();

        return services;
    }
}
