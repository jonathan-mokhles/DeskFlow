using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeskFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestDetailsJson",
                table: "Tickets",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ServiceCatalogItemId",
                table: "Tickets",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceCatalogItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    SupportGroupId = table.Column<int>(type: "int", nullable: false),
                    RequiresApproval = table.Column<bool>(type: "bit", nullable: false),
                    ApproverUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FormFieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceCatalogItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceCatalogItems_AspNetUsers_ApproverUserId",
                        column: x => x.ApproverUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceCatalogItems_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceCatalogItems_SupportGroups_SupportGroupId",
                        column: x => x.SupportGroupId,
                        principalTable: "SupportGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_ServiceCatalogItemId",
                table: "Tickets",
                column: "ServiceCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_ApproverUserId",
                table: "ServiceCatalogItems",
                column: "ApproverUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_CategoryId",
                table: "ServiceCatalogItems",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_SupportGroupId",
                table: "ServiceCatalogItems",
                column: "SupportGroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_ServiceCatalogItems_ServiceCatalogItemId",
                table: "Tickets",
                column: "ServiceCatalogItemId",
                principalTable: "ServiceCatalogItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_ServiceCatalogItems_ServiceCatalogItemId",
                table: "Tickets");

            migrationBuilder.DropTable(
                name: "ServiceCatalogItems");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_ServiceCatalogItemId",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "RequestDetailsJson",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "ServiceCatalogItemId",
                table: "Tickets");
        }
    }
}
