using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyProject.AccessDatas.Migrations;

/// <inheritdoc />
public partial class _20261218072420_AddProjectSetup : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProjectSetup",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Env = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: true),
                Client = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Url = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                Server = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                Db = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                DbType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                ConcurrencyStamp = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                DeletedBy = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProjectSetup", x => x.Id);
            });

        migrationBuilder.InsertData(
            table: "ProjectSetup",
            columns: ["Id", "Env", "Name", "Description", "Client", "Url", "Server", "Db", "DbType", "IsEnabled", "CreatedAt", "UpdatedAt", "ConcurrencyStamp", "IsDeleted"],
            values: new object[,]
            {
                { 1, "production", "LK 雲考勤", null, "LK · Production", "http://210.61.2.211/LKRIMSWeb/Auths/login1", "210.61.2.211,55997", "RIMS_Attendance", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-1", false },
                { 2, "production", "LK 企業入口", null, "LK · Production", "http://210.61.2.211/LKWeb40/Login.aspx", "210.61.2.211,55997", "LKBlzdb", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-2", false },
                { 3, "production", "LK 薪資", null, "LK · Production", "http://210.61.2.211/LKWeb20/", "210.61.2.211,55997", "LKdb", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-3", false },
                { 4, "production", "HCCMS 報關系統", null, "HCCMS · Production · Azure", "https://hccmsweb-hueycvaueafza4c2.japanwest-01.azurewebsites.net/Auths/login2", "sl-dbp.database.windows.net,1433", "hccms", "Azure SQL", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-4", false },
                { 5, "staging", "LK 雲考勤", null, "LK · Staging · ngrok", "https://slstage.ap.ngrok.io/LKRIMSWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "RIMS_Attendance", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-5", false },
                { 6, "staging", "SLBlazor", null, "SL · Staging · ngrok", "https://slstage.ap.ngrok.io/SLBlzWeb/Auths/login1", "1.tcp.jp.ngrok.io,20629", "SLBlazorDB", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-6", false },
                { 7, "staging", "HCCMS 報關系統", null, "HCCMS · Staging · ngrok", "https://slstage.ap.ngrok.io/HCCMSWeb/Auths/login2", "1.tcp.jp.ngrok.io,20629", "hccms", "SQL Server", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-7", false },
                { 8, "staging", "Dashboard", null, "Dashboard · Staging", "https://dashboard.jkstage.cc/", @"C:\Data\MyProject\DB\BackendDB.db", "BackendDB.db", "SQLite", true, new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), new DateTime(2026, 12, 18, 7, 24, 20, DateTimeKind.Utc), "project-monitor-seed-8", false },
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProjectSetup_Env_Name",
            table: "ProjectSetup",
            columns: new[] { "Env", "Name" },
            unique: true,
            filter: "\"IsDeleted\" = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProjectSetup");
    }
}
