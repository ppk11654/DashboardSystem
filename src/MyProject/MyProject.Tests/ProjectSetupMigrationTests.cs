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
    [Fact]
    public async Task Migrate_ShouldSeedEightExistingTargetsExactlyOnce()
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
                .Select(x => new { x.Env, x.Name, x.Client, x.Url, x.Server, x.Db, x.DbType })
                .ToListAsync();

            var expected = new[]
            {
                ("production", "LK 雲考勤", "LK · Production", "http://210.61.2.211/LKRIMSWeb/Auths/login1", "210.61.2.211,55997", "RIMS_Attendance", "SQL Server"),
                ("production", "LK 企業入口", "LK · Production", "http://210.61.2.211/LKWeb40/Login.aspx", "210.61.2.211,55997", "LKBlzdb", "SQL Server"),
                ("production", "LK 薪資", "LK · Production", "http://210.61.2.211/LKWeb20/", "210.61.2.211,55997", "LKdb", "SQL Server"),
                ("production", "HCCMS 報關系統", "HCCMS · Production · Azure", "https://hccmsweb-hueycvaueafza4c2.japanwest-01.azurewebsites.net/Auths/login2", "sl-dbp.database.windows.net,1433", "hccms", "Azure SQL"),
                ("staging", "LK 雲考勤", "LK · Staging · ngrok", "https://slstage.ap.ngrok.io/LKRIMSWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "RIMS_Attendance", "SQL Server"),
                ("staging", "SLBlazor", "SL · Staging · ngrok", "https://slstage.ap.ngrok.io/SLBlzWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "SLBlazorDB", "SQL Server"),
                ("staging", "HCCMS 報關系統", "HCCMS · Staging · ngrok", "https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2", "1.tcp.jp.ngrok.io,20629", "hccms", "SQL Server"),
                ("staging", "Dashboard", "Dashboard · Staging", "https://dashboard.jkstage.cc/", @"C:\Data\MyProject\DB\BackendDB.db", "BackendDB.db", "SQLite"),
            };
            Assert.Equal(
                expected.OrderBy(x => x.Item1).ThenBy(x => x.Item2),
                projects.Select(x => (x.Env, x.Name, x.Client, x.Url, x.Server, x.Db, x.DbType)).OrderBy(x => x.Env).ThenBy(x => x.Name));
        }

        await using (var context = new BackendDBContext(options))
        {
            await context.Database.MigrateAsync();
            Assert.Equal(8, await context.ProjectSetup.CountAsync());
        }
    }
}
