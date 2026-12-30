using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MyProject.AccessDatas;

#nullable disable

namespace MyProject.AccessDatas.Migrations;

[DbContext(typeof(BackendDBContext))]
[Migration("20261222090000_AddSignedHongtuApiMonitor")]
public partial class AddSignedHongtuApiMonitor : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "HttpMethod",
            table: "ProjectSetup",
            type: "TEXT",
            maxLength: 10,
            nullable: false,
            defaultValue: "GET");

        migrationBuilder.AddColumn<string>(
            name: "RequestBody",
            table: "ProjectSetup",
            type: "TEXT",
            maxLength: 4000,
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "UseHongtuSignature",
            table: "ProjectSetup",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.Sql("""
            INSERT INTO "ProjectSetup" ("Env", "Name", "Client", "Url", "Server", "Db", "DbType", "HttpMethod", "RequestBody", "UseHongtuSignature", "IsEnabled", "CreatedAt", "UpdatedAt", "ConcurrencyStamp", "IsDeleted")
            SELECT 'staging', 'HongTu 人員 API', 'HongTu · Staging VPN', 'http://192.168.1.2/v1/api/person/list', '', '', '', 'POST', '{"pageNum":1,"pageSize":1}', 1, 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'project-monitor-hongtu-9', 0
            WHERE NOT EXISTS (SELECT 1 FROM "ProjectSetup" WHERE "Env" = 'staging' AND "Name" = 'HongTu 人員 API');
            """);
        migrationBuilder.Sql("""
            INSERT INTO "ProjectSetup" ("Env", "Name", "Client", "Url", "Server", "Db", "DbType", "HttpMethod", "RequestBody", "UseHongtuSignature", "IsEnabled", "CreatedAt", "UpdatedAt", "ConcurrencyStamp", "IsDeleted")
            SELECT 'staging', 'HongTu 設備 API', 'HongTu · Staging VPN', 'http://192.168.1.2/v1/api/device/list', '', '', '', 'POST', '{"pageNum":1,"pageSize":1}', 1, 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'project-monitor-hongtu-10', 0
            WHERE NOT EXISTS (SELECT 1 FROM "ProjectSetup" WHERE "Env" = 'staging' AND "Name" = 'HongTu 設備 API');
            """);
        migrationBuilder.Sql("""
            INSERT INTO "ProjectSetup" ("Env", "Name", "Client", "Url", "Server", "Db", "DbType", "HttpMethod", "RequestBody", "UseHongtuSignature", "IsEnabled", "CreatedAt", "UpdatedAt", "ConcurrencyStamp", "IsDeleted")
            SELECT 'staging', 'HongTu 考勤明細 API', 'HongTu · Staging VPN', 'http://192.168.1.2/v1/api/attendance/detail/page', '', '', '', 'POST', '{"pageNum":1,"pageSize":1,"startDate":"{{todayStartUnixMs}}","endDate":"{{todayEndUnixMs}}"}', 1, 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'project-monitor-hongtu-11', 0
            WHERE NOT EXISTS (SELECT 1 FROM "ProjectSetup" WHERE "Env" = 'staging' AND "Name" = 'HongTu 考勤明細 API');
            """);
        migrationBuilder.Sql("""
            INSERT INTO "ProjectSetup" ("Env", "Name", "Client", "Url", "Server", "Db", "DbType", "HttpMethod", "RequestBody", "UseHongtuSignature", "IsEnabled", "CreatedAt", "UpdatedAt", "ConcurrencyStamp", "IsDeleted")
            SELECT 'staging', 'HongTu 日考勤統計 API', 'HongTu · Staging VPN', 'http://192.168.1.2/v1/api/attendance/person/statistic/day/list', '', '', '', 'POST', '{"pageNum":1,"pageSize":1,"startTime":"{{today}}","endTime":"{{today}}"}', 1, 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 'project-monitor-hongtu-12', 0
            WHERE NOT EXISTS (SELECT 1 FROM "ProjectSetup" WHERE "Env" = 'staging' AND "Name" = 'HongTu 日考勤統計 API');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM \"ProjectSetup\" WHERE \"Env\" = 'staging' AND \"Name\" IN ('HongTu 人員 API', 'HongTu 設備 API', 'HongTu 考勤明細 API', 'HongTu 日考勤統計 API');");
        migrationBuilder.DropColumn("HttpMethod", "ProjectSetup");
        migrationBuilder.DropColumn("RequestBody", "ProjectSetup");
        migrationBuilder.DropColumn("UseHongtuSignature", "ProjectSetup");
    }
}
