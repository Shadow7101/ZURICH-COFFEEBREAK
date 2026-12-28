using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227153451_SessaoPorCookie : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "UserId",
            table: "UserTokens",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.AddColumn<string>(
            name: "CsrfToken",
            table: "UserTokens",
            type: "varchar(64)",
            unicode: false,
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "LastUsedAt",
            table: "UserTokens",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "SecurityStamp",
            table: "UserTokens",
            type: "uniqueidentifier",
            nullable: true);

        // Os refresh tokens deixam de existir: ficam revogados e não viram sessões.
        migrationBuilder.Sql("UPDATE UserTokens SET RevokedAt = SYSUTCDATETIME() WHERE [Type] = 1 AND RevokedAt IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DELETE FROM UserTokens WHERE UserId IS NULL");

        migrationBuilder.DropColumn(
            name: "CsrfToken",
            table: "UserTokens");

        migrationBuilder.DropColumn(
            name: "LastUsedAt",
            table: "UserTokens");

        migrationBuilder.DropColumn(
            name: "SecurityStamp",
            table: "UserTokens");

        migrationBuilder.AlterColumn<Guid>(
            name: "UserId",
            table: "UserTokens",
            type: "uniqueidentifier",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);
    }
}
