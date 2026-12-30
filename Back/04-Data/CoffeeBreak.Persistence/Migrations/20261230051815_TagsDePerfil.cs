using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230051815_TagsDePerfil : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RoleTags",
            columns: table => new
            {
                RoleTagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoleTags", x => x.RoleTagId);
                table.ForeignKey(
                    name: "FK_RoleTags_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RoleTags_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RoleTags_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RoleRoleTags",
            columns: table => new
            {
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RoleTagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RoleRoleTags", x => new { x.RoleId, x.RoleTagId });
                table.ForeignKey(
                    name: "FK_RoleRoleTags_RoleTags_RoleTagId",
                    column: x => x.RoleTagId,
                    principalTable: "RoleTags",
                    principalColumn: "RoleTagId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RoleRoleTags_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "RoleId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RoleRoleTags_RoleTagId",
            table: "RoleRoleTags",
            column: "RoleTagId");

        migrationBuilder.CreateIndex(
            name: "IX_RoleTags_CreatedById",
            table: "RoleTags",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_RoleTags_DeletedById",
            table: "RoleTags",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_RoleTags_Name",
            table: "RoleTags",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_RoleTags_UpdatedById",
            table: "RoleTags",
            column: "UpdatedById");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RoleRoleTags");

        migrationBuilder.DropTable(
            name: "RoleTags");
    }
}
