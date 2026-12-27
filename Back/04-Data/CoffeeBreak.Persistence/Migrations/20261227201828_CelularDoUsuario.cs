using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227201828_CelularDoUsuario : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "MobilePhone",
            table: "Users",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"),
            column: "MobilePhone",
            value: null);

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"),
            column: "MobilePhone",
            value: null);

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"),
            column: "MobilePhone",
            value: null);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MobilePhone",
            table: "Users");
    }
}
