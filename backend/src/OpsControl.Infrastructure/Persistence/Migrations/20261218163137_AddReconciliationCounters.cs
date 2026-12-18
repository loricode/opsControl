using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpsControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReconciliationCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "excluded_orders",
                table: "reconciliation_runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "matched_orders",
                table: "reconciliation_runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "excluded_orders",
                table: "reconciliation_runs");

            migrationBuilder.DropColumn(
                name: "matched_orders",
                table: "reconciliation_runs");
        }
    }
}
