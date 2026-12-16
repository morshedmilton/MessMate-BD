using MessMate.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI;

public static class AuthMessBllRegistration
{
    public static IServiceCollection AddAuthMessBll(this IServiceCollection services)
    {
        // registered by member 1 (auth + mess); OTP mails are sent by this service
        services.AddScoped<IEmailService, EmailService>();

        return services;
    }
}
