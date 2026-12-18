using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpsControl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIncidentPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "priority",
                table: "incidents",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Medium");

            migrationBuilder.AddColumn<string>(
                name: "reference",
                table: "incidents",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "incidents",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateIndex(
                name: "ix_incidents_rule_code_reference",
                table: "incidents",
                columns: new[] { "rule_code", "reference" },
                unique: true,
                filter: "status IN ('Open', 'InReview') AND rule_code IN ('C2', 'C3', 'C4')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_incidents_rule_code_reference",
                table: "incidents");

            migrationBuilder.DropColumn(
                name: "priority",
                table: "incidents");

            migrationBuilder.DropColumn(
                name: "reference",
                table: "incidents");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "incidents");
        }
    }
}
