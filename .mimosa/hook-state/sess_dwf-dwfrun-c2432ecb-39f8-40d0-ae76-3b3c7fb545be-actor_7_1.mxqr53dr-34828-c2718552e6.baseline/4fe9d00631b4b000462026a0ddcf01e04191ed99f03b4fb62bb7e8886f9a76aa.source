using MessMate.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.BLL.DI
{
    public static class AuthMessBllRegistration
    {
        public static IServiceCollection AddAuthMessBll(this IServiceCollection services)
        {
            // registered by member 1 (auth + mess); OTP mails are sent by this service
            services.AddScoped<IEmailService, EmailService>();

            services.AddScoped<IAuthService, AuthService>();

            // The mess and invitation services come from the parallel agent; the names are fixed by the contract.
            services.AddScoped<IMessService, MessService>();
            services.AddScoped<IInvitationService, InvitationService>();

            return services;
        }
    }
}
