using Microsoft.EntityFrameworkCore;
using MyProject.AccessDatas;
using MyProject.AccessDatas.Models;
using MyProject.Business.Services.DataAccess;
using MyProject.Dtos.Models;
using MyProject.Models.AdapterModel;
using MyProject.Web.Client;
using MyProject.Web.Client.Api;
using MyProject.Web.Extensions;
using MyProject.Web.ProjectMonitor;

namespace MyProject.Tests;

public sealed class ProjectSetupContractTests
{
    [Fact]
    public void ClientProgram_ShouldRegisterProjectSetupApi()
    {
        var program = File.ReadAllText(Path.Combine(SourceTree.Client, "Program.cs"));

        Assert.Contains("builder.Services.AddProjectClientCustomizations();", program, StringComparison.Ordinal);

        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddProjectClientCustomizations();
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ProjectSetupApi));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ProjectMonitorApi));
    }

    [Fact]
    public void AddApplicationServices_ShouldRegisterProjectMonitorAndSetupServices()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();

        services.AddApplicationServices();

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IProjectMonitorService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ProjectSetupService));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IProjectSetupMonitorReader));
    }

    [Fact]
    public void BackendDbContext_ShouldApplyProjectSetupUniqueIndexFromCustomization()
    {
        var options = new DbContextOptionsBuilder<BackendDBContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        using var context = new BackendDBContext(options);
        var entity = context.Model.FindEntityType(typeof(ProjectSetup));
        var index = Assert.Single(entity!.GetIndexes(), item => item.Properties.Select(property => property.Name).SequenceEqual(["Env", "Name"]));

        Assert.Equal("\"IsDeleted\" = 0", index.GetFilter());
    }

    // spectra-scenario: project-setup / Maintain monitored project settings
    [Fact]
    public void ProjectSetupModels_ShouldExposeMonitorFieldsWithoutCredentials()
    {
        var types = new[]
        {
            typeof(ProjectSetup),
            typeof(ProjectSetupCreateUpdateDto),
            typeof(ProjectSetupDto),
            typeof(ProjectSetupAdapterModel),
        };
        var expectedProperties = new[] { "Env", "Name", "Client", "Url", "Server", "Db", "DbType", "HttpMethod", "RequestBody", "UseHongtuSignature" };
        var forbiddenProperties = new[] { "Username", "UserName", "Password", "ConnectionString" };

        foreach (var type in types)
        {
            foreach (var property in expectedProperties)
            {
                Assert.NotNull(type.GetProperty(property));
            }

            foreach (var property in forbiddenProperties)
            {
                Assert.Null(type.GetProperty(property));
            }
        }
    }
}
