using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeskFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDynamicServiceRequestForms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestDetailsJson",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "FormFieldsJson",
                table: "ServiceCatalogItems");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestDetailsJson",
                table: "Tickets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FormFieldsJson",
                table: "ServiceCatalogItems",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
