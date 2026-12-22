using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyProject.AccessDatas;

namespace MyProject.Tests;

public sealed class ProjectSetupMigrationTests
{
    private const string PreviousMigration = "20261120054158_AddSystemReportAndCapacitySnapshot";

    // spectra-scenario: project-setup / Upgrade with existing monitor defaults
    // spectra-scenario: project-monitor / Probe read-only HongTu API targets through the VPN
    [Fact]
    public async Task Migrate_ShouldSeedTwelveExistingTargetsExactlyOnce()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<BackendDBContext>().UseSqlite(connection).Options;

        await using (var context = new BackendDBContext(options))
        {
            await context.Database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await context.Database.MigrateAsync();
        }

        await using (var context = new BackendDBContext(options))
        {
            var projects = await context.ProjectSetup.AsNoTracking()
                .Select(x => new { x.Env, x.Name, x.Client, x.Url, x.Server, x.Db, x.DbType, x.HttpMethod, x.RequestBody, x.UseHongtuSignature })
                .ToListAsync();

            var expected = new[]
            {
                ("production", "LK 雲考勤", "LK · Production", "http://210.61.2.211/LKRIMSWeb/Auths/login1", "210.61.2.211,55997", "RIMS_Attendance", "SQL Server", "GET", null, false),
                ("production", "LK 企業入口", "LK · Production", "http://210.61.2.211/LKWeb40/Login.aspx", "210.61.2.211,55997", "LKBlzdb", "SQL Server", "GET", null, false),
                ("production", "LK 薪資", "LK · Production", "http://210.61.2.211/LKWeb20/", "210.61.2.211,55997", "LKdb", "SQL Server", "GET", null, false),
                ("production", "HCCMS 報關系統", "HCCMS · Production · Azure", "https://hccmsweb-hueycvaueafza4c2.japanwest-01.azurewebsites.net/Auths/login2", "sl-dbp.database.windows.net,1433", "hccms", "Azure SQL", "GET", null, false),
                ("staging", "LK 雲考勤", "LK · Staging · ngrok", "https://slstage.ap.ngrok.io/LKRIMSWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "RIMS_Attendance", "SQL Server", "GET", null, false),
                ("staging", "SLBlazor", "SL · Staging · ngrok", "https://slstage.ap.ngrok.io/SLBlzWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "SLBlazorDB", "SQL Server", "GET", null, false),
                ("staging", "HCCMS 報關系統", "HCCMS · Staging · ngrok", "https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2", "1.tcp.jp.ngrok.io,20629", "hccms", "SQL Server", "GET", null, false),
                ("staging", "Dashboard", "Dashboard · Staging", "https://dashboard.jkstage.cc/", @"C:\Data\MyProject\DB\BackendDB.db", "BackendDB.db", "SQLite", "GET", null, false),
                ("staging", "HongTu 人員 API", "HongTu · Staging VPN", "http://192.168.1.2/v1/api/person/list", "", "", "", "POST", "{\"pageNum\":1,\"pageSize\":1}", true),
                ("staging", "HongTu 設備 API", "HongTu · Staging VPN", "http://192.168.1.2/v1/api/device/list", "", "", "", "POST", "{\"pageNum\":1,\"pageSize\":1}", true),
                ("staging", "HongTu 考勤明細 API", "HongTu · Staging VPN", "http://192.168.1.2/v1/api/attendance/detail/page", "", "", "", "POST", "{\"pageNum\":1,\"pageSize\":1,\"startDate\":\"{{todayStartUnixMs}}\",\"endDate\":\"{{todayEndUnixMs}}\"}", true),
                ("staging", "HongTu 日考勤統計 API", "HongTu · Staging VPN", "http://192.168.1.2/v1/api/attendance/person/statistic/day/list", "", "", "", "POST", "{\"pageNum\":1,\"pageSize\":1,\"startTime\":\"{{today}}\",\"endTime\":\"{{today}}\"}", true),
            };
            Assert.Equal(
                expected.OrderBy(x => x.Item1).ThenBy(x => x.Item2),
                projects.Select(x => (x.Env, x.Name, x.Client, x.Url, x.Server, x.Db, x.DbType, x.HttpMethod, x.RequestBody, x.UseHongtuSignature)).OrderBy(x => x.Env).ThenBy(x => x.Name));
        }

        await using (var context = new BackendDBContext(options))
        {
            await context.Database.MigrateAsync();
            Assert.Equal(12, await context.ProjectSetup.CountAsync());
        }
    }
}
