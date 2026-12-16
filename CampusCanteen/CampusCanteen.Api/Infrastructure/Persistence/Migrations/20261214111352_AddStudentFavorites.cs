using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusCanteen.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214111352_AddStudentFavorites : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StudentFavorites",
            columns: table => new
            {
                StudentId = table.Column<Guid>(type: "TEXT", nullable: false),
                MenuItemId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentFavorites", x => new { x.StudentId, x.MenuItemId });
                table.ForeignKey(
                    name: "FK_StudentFavorites_MenuItems_MenuItemId",
                    column: x => x.MenuItemId,
                    principalTable: "MenuItems",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StudentFavorites_StudentAccounts_StudentId",
                    column: x => x.StudentId,
                    principalTable: "StudentAccounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StudentFavorites_MenuItemId",
            table: "StudentFavorites",
            column: "MenuItemId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StudentFavorites");
    }
}
