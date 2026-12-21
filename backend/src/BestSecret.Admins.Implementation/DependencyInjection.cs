using BestSecret.Admins.Commands;
using BestSecret.Admins.Implementation.Commands;
using BestSecret.Admins.Implementation.Passwords;
using BestSecret.Admins.Implementation.Queries;
using BestSecret.Admins.Implementation.Validators;
using BestSecret.Admins.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Admins.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretAdmins(this IServiceCollection services)
    {
        services.AddTransient<IEnsureFirstAdminCommand, EnsureFirstAdminCommand>();
        services.AddTransient<IAuthenticateAdminCommand, AuthenticateAdminCommand>();
        services.AddTransient<IGetAdminSessionQuery, GetAdminSessionQuery>();
        services.AddTransient<IGetAdminUsersQuery, GetAdminUsersQuery>();
        services.AddTransient<ICreateAdminUserCommand, CreateAdminUserCommand>();
        services.AddTransient<IDeleteAdminUserCommand, DeleteAdminUserCommand>();
        services.AddTransient<ISetAdminPasswordCommand, SetAdminPasswordCommand>();
        services.AddTransient<IChangeOwnPasswordCommand, ChangeOwnPasswordCommand>();
        services.AddSingleton<IAdminUserValidator, AdminUserValidator>();
        services.AddSingleton<IAdminPasswordHasher, AdminPasswordHasher>();

        return services;
    }
}
