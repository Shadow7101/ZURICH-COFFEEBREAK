using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101180047_NascimentoECpfDoUsuario : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "BirthDate",
            table: "Users",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Cpf",
            table: "Users",
            type: "nvarchar(11)",
            maxLength: 11,
            nullable: true);

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"),
            columns: new[] { "BirthDate", "Cpf" },
            values: new object[] { null, null });

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"),
            columns: new[] { "BirthDate", "Cpf" },
            values: new object[] { null, null });

        migrationBuilder.UpdateData(
            table: "Users",
            keyColumn: "UserId",
            keyValue: new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"),
            columns: new[] { "BirthDate", "Cpf" },
            values: new object[] { null, null });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BirthDate",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "Cpf",
            table: "Users");
    }
}
