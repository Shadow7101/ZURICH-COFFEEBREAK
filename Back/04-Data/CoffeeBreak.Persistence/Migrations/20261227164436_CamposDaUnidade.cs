using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227164436_CamposDaUnidade : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "City",
            table: "BusinessUnits",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Code",
            table: "BusinessUnits",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ManagerId",
            table: "BusinessUnits",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "State",
            table: "BusinessUnits",
            type: "nvarchar(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"),
            columns: new[] { "City", "Code", "ManagerId", "State" },
            values: new object[] { null, null, null, null });

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7af24cb9-25e1-4131-8d89-4184a752e6fd"),
            columns: new[] { "City", "Code", "ManagerId", "State" },
            values: new object[] { null, null, null, null });

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_Code",
            table: "BusinessUnits",
            column: "Code",
            unique: true,
            filter: "[Code] IS NOT NULL AND [IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_ManagerId",
            table: "BusinessUnits",
            column: "ManagerId");

        migrationBuilder.AddForeignKey(
            name: "FK_BusinessUnits_Users_ManagerId",
            table: "BusinessUnits",
            column: "ManagerId",
            principalTable: "Users",
            principalColumn: "UserId",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_BusinessUnits_Users_ManagerId",
            table: "BusinessUnits");

        migrationBuilder.DropIndex(
            name: "IX_BusinessUnits_Code",
            table: "BusinessUnits");

        migrationBuilder.DropIndex(
            name: "IX_BusinessUnits_ManagerId",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "City",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "Code",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "ManagerId",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "State",
            table: "BusinessUnits");
    }
}
