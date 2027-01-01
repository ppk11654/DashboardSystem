using Microsoft.Extensions.DependencyInjection;
using MyProject.Business.Services.DataAccess;
using MyProject.Web.ProjectMonitor;

namespace MyProject.Web.Extensions;

#region Customizations
public static partial class ServiceCollectionExtensions
{    
    static partial void AddCustomApplicationServices(IServiceCollection services)
    {
        services.AddHttpClient("ProjectMonitor", client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<IProjectMonitorService, ProjectMonitorService>();
        services.AddOptions<ProjectMonitorOptions>().BindConfiguration("ProjectMonitor");
        services.AddScoped<ProjectSetupService>();
        services.AddScoped<IProjectSetupMonitorReader>(sp => sp.GetRequiredService<ProjectSetupService>());
    }
}
#endregion
