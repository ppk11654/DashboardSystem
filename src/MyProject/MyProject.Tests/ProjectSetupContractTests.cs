using MyProject.AccessDatas.Models;
using MyProject.Dtos.Models;
using MyProject.Models.AdapterModel;

namespace MyProject.Tests;

public sealed class ProjectSetupContractTests
{
    [Fact]
    public void ClientProgram_ShouldRegisterProjectSetupApi()
    {
        var program = File.ReadAllText(Path.Combine(SourceTree.Client, "Program.cs"));

        Assert.Contains("builder.Services.AddScoped<ProjectSetupApi>();", program, StringComparison.Ordinal);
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
