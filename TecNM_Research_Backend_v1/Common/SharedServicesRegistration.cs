using TecNM.Research.Infrastructure;

namespace TecNM.Research.Common;

public static class SharedServicesRegistration
{
    public static IServiceCollection AddResearchSharedServices(this IServiceCollection services)
    {
        services.AddProblemDetails(o => o.CustomizeProblemDetails = context =>
            Features.Authentication.SecurityProblems.Enrich(context.ProblemDetails, context.HttpContext));
        services.AddExceptionHandler<ApiFaultHandler>();
        services.AddScoped<ILocalFileStorage, LocalFileStorage>();
        return services;
    }
}