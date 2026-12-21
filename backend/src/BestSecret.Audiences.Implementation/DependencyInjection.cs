using BestSecret.Audiences.Commands;
using BestSecret.Audiences.Implementation.Commands;
using BestSecret.Audiences.Implementation.Queries;
using BestSecret.Audiences.Implementation.Validators;
using BestSecret.Audiences.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Audiences.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretAudiences(this IServiceCollection services)
    {
        services.AddTransient<IGetAudiencesQuery, GetAudiencesQuery>();
        services.AddTransient<IGetAudienceQuery, GetAudienceQuery>();
        services.AddTransient<ISetAudienceImageCommand, SetAudienceImageCommand>();
        services.AddTransient<IUpdateAudienceCommand, UpdateAudienceCommand>();
        services.AddTransient<IAudienceValidator, AudienceValidator>();

        return services;
    }
}
