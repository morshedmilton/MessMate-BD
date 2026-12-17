using MessMate.DAL.DI;
using MessMate.DAL.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL;

public static class DependencyInjection
{
    public static IServiceCollection AddDal(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        // Each member owns their own slice, so nobody edits a shared file.
        services.AddAuthMessDal();
        services.AddMealDal();
        services.AddBazarDal();
        services.AddBillingDal();

        return services;
    }
}
