using MyProject.Dtos.Admins;

namespace MyProject.Web.Client.Views.Admins;

public sealed record ProjectMonitorSummary(
    int ProjectCount,
    int WebsiteNormalCount,
    int WebsiteAverageResponseTimeMs,
    int DatabaseNormalCount,
    int DatabaseConfiguredCount,
    int ConfiguredScheduleCount);

public sealed record ProjectMonitorServerSummary(string Server, int ProjectCount);

public static class ProjectMonitorPresentation
{
    public static ProjectMonitorSummary Summarize(IReadOnlyCollection<ProjectMonitorResultDto> items)
    {
        var websiteAverage = items.Count == 0 ? 0 : (int)Math.Round(items.Average(x => x.WebResponseTimeMs));
        return new ProjectMonitorSummary(
            items.Count,
            items.Count(x => x.WebIsNormal),
            websiteAverage,
            items.Count(x => x.DbIsNormal && x.DbIsConfigured),
            items.Count(x => x.DbIsConfigured),
            0);
    }

    public static IReadOnlyList<ProjectMonitorServerSummary> SummarizeServers(IReadOnlyCollection<ProjectMonitorResultDto> items) =>
        items.Where(x => x.DbIsConfigured).GroupBy(x => x.Server, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ProjectMonitorServerSummary(group.Key, group.Count()))
            .OrderByDescending(x => x.ProjectCount)
            .ThenBy(x => x.Server, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<ProjectMonitorResultDto> Filter(
        IReadOnlyCollection<ProjectMonitorResultDto> items,
        string? environment,
        string? searchTerm)
    {
        var query = searchTerm?.Trim();
        return items.Where(item =>
                (string.IsNullOrWhiteSpace(environment)
                    || string.Equals(environment, "all", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Env, environment, StringComparison.OrdinalIgnoreCase))
                && (string.IsNullOrEmpty(query)
                    || string.Join(' ', item.Env, item.Name, item.Client, item.Url, item.Server, item.Db, item.DbType)
                        .Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }
}
