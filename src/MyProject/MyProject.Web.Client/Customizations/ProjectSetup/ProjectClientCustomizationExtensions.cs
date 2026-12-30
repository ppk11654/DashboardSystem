using Microsoft.Extensions.DependencyInjection;
using MyProject.Web.Client.Api;

namespace MyProject.Web.Client;

public static class ProjectClientCustomizationExtensions
{
    public static IServiceCollection AddProjectClientCustomizations(this IServiceCollection services)
    {
        services.AddScoped<ProjectMonitorApi>();
        services.AddScoped<ProjectSetupApi>();
        return services;
    }
}
