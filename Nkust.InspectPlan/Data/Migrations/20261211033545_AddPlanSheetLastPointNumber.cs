using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nkust.InspectPlan.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanSheetLastPointNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastPointNumber",
                table: "PlanSheets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // 既有平面圖：以曾用過的最大編號（含已軟刪除的標記點）回填，之後由 PlanSheet 接續配號。
            migrationBuilder.Sql("""
                UPDATE s
                SET s.LastPointNumber = ISNULL((SELECT MAX(p.Number) FROM InspectionPoints p WHERE p.PlanSheetId = s.Id), 0)
                FROM PlanSheets s;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPointNumber",
                table: "PlanSheets");
        }
    }
}
