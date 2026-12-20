using BestSecret.Audiences.Queries;
using BestSecret.Audiences.Implementation.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace BestSecret.Audiences.Implementation;

public static class DependencyInjection
{
    public static IServiceCollection AddBestSecretAudiences(this IServiceCollection services)
    {
        services.AddTransient<IGetAudiencesQuery, GetAudiencesQuery>();

        return services;
    }
}
