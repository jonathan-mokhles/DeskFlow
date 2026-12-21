using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DeskFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Categories_Departments_DepartmentId",
                table: "Categories");

            migrationBuilder.RenameColumn(
                name: "DepartmentId",
                table: "Categories",
                newName: "DefaultSupportGroupId");

            migrationBuilder.RenameIndex(
                name: "IX_Categories_DepartmentId",
                table: "Categories",
                newName: "IX_Categories_DefaultSupportGroupId");

            migrationBuilder.AddColumn<int>(
                name: "SupportGroupId",
                table: "Tickets",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SupportGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupportGroupMembers",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SupportGroupId = table.Column<int>(type: "int", nullable: false),
                    Responsibility = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportGroupMembers", x => new { x.UserId, x.SupportGroupId });
                    table.ForeignKey(
                        name: "FK_SupportGroupMembers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SupportGroupMembers_SupportGroups_SupportGroupId",
                        column: x => x.SupportGroupId,
                        principalTable: "SupportGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2,
                column: "DefaultSupportGroupId",
                value: 3);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3,
                column: "DefaultSupportGroupId",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 4,
                column: "DefaultSupportGroupId",
                value: 3);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 6,
                column: "DefaultSupportGroupId",
                value: 3);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 7,
                column: "DefaultSupportGroupId",
                value: 3);

            migrationBuilder.InsertData(
                table: "SupportGroups",
                columns: new[] { "Id", "Description", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "First-line support and general IT requests", true, "Service Desk" },
                    { 2, "Network, connectivity, and VPN support", true, "Network" },
                    { 3, "Business application, software, and account support", true, "Application Support" },
                    { 4, "Office maintenance and physical access support", true, "Facilities Support" }
                });

            migrationBuilder.Sql(@"
                UPDATE Categories
                SET DefaultSupportGroupId = CASE
                    WHEN Id = 3 THEN 2
                    WHEN Id IN (2, 4, 6, 7, 10, 11) THEN 3
                    WHEN Id IN (13, 15) THEN 4
                    ELSE 1
                END;

                UPDATE Tickets
                SET SupportGroupId = Categories.DefaultSupportGroupId
                FROM Tickets
                INNER JOIN Categories ON Tickets.CategoryId = Categories.Id;
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_SupportGroupId",
                table: "Tickets",
                column: "SupportGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportGroupMembers_SupportGroupId",
                table: "SupportGroupMembers",
                column: "SupportGroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_SupportGroups_DefaultSupportGroupId",
                table: "Categories",
                column: "DefaultSupportGroupId",
                principalTable: "SupportGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_SupportGroups_SupportGroupId",
                table: "Tickets",
                column: "SupportGroupId",
                principalTable: "SupportGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Categories_SupportGroups_DefaultSupportGroupId",
                table: "Categories");

            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_SupportGroups_SupportGroupId",
                table: "Tickets");

            migrationBuilder.DropTable(
                name: "SupportGroupMembers");

            migrationBuilder.DropTable(
                name: "SupportGroups");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_SupportGroupId",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "SupportGroupId",
                table: "Tickets");

            migrationBuilder.RenameColumn(
                name: "DefaultSupportGroupId",
                table: "Categories",
                newName: "DepartmentId");

            migrationBuilder.RenameIndex(
                name: "IX_Categories_DefaultSupportGroupId",
                table: "Categories",
                newName: "IX_Categories_DepartmentId");

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2,
                column: "DepartmentId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3,
                column: "DepartmentId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 4,
                column: "DepartmentId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 6,
                column: "DepartmentId",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 7,
                column: "DepartmentId",
                value: 2);

            migrationBuilder.AddForeignKey(
                name: "FK_Categories_Departments_DepartmentId",
                table: "Categories",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
