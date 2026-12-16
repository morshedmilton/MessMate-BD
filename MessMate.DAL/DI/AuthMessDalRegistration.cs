using MessMate.DAL.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DAL.DI;

public static class AuthMessDalRegistration
{
    public static IServiceCollection AddAuthMessDal(this IServiceCollection services)
    {
        // M1's slice only: auth, mess and invitation repositories.
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOtpRepository, OtpRepository>();
        services.AddScoped<IMessRepository, MessRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();

        return services;
    }
}
