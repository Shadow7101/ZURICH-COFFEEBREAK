using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227164854_PaisesEstados : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CountryId",
            table: "BusinessUnits",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "StateId",
            table: "BusinessUnits",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Countries",
            columns: table => new
            {
                CountryId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Countries", x => x.CountryId);
            });

        migrationBuilder.CreateTable(
            name: "States",
            columns: table => new
            {
                StateId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                CountryId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_States", x => x.StateId);
                table.ForeignKey(
                    name: "FK_States_Countries_CountryId",
                    column: x => x.CountryId,
                    principalTable: "Countries",
                    principalColumn: "CountryId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"),
            columns: new[] { "CountryId", "StateId" },
            values: new object[] { null, null });

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7af24cb9-25e1-4131-8d89-4184a752e6fd"),
            columns: new[] { "CountryId", "StateId" },
            values: new object[] { null, null });

        migrationBuilder.InsertData(
            table: "Countries",
            columns: new[] { "CountryId", "Code", "Name" },
            values: new object[] { 76, "BR", "Brasil" });

        migrationBuilder.InsertData(
            table: "States",
            columns: new[] { "StateId", "Code", "CountryId", "Name" },
            values: new object[,]
            {
                { 11, "RO", 76, "Rondônia" },
                { 12, "AC", 76, "Acre" },
                { 13, "AM", 76, "Amazonas" },
                { 14, "RR", 76, "Roraima" },
                { 15, "PA", 76, "Pará" },
                { 16, "AP", 76, "Amapá" },
                { 17, "TO", 76, "Tocantins" },
                { 21, "MA", 76, "Maranhão" },
                { 22, "PI", 76, "Piauí" },
                { 23, "CE", 76, "Ceará" },
                { 24, "RN", 76, "Rio Grande do Norte" },
                { 25, "PB", 76, "Paraíba" },
                { 26, "PE", 76, "Pernambuco" },
                { 27, "AL", 76, "Alagoas" },
                { 28, "SE", 76, "Sergipe" },
                { 29, "BA", 76, "Bahia" },
                { 31, "MG", 76, "Minas Gerais" },
                { 32, "ES", 76, "Espírito Santo" },
                { 33, "RJ", 76, "Rio de Janeiro" },
                { 35, "SP", 76, "São Paulo" },
                { 41, "PR", 76, "Paraná" },
                { 42, "SC", 76, "Santa Catarina" },
                { 43, "RS", 76, "Rio Grande do Sul" },
                { 50, "MS", 76, "Mato Grosso do Sul" },
                { 51, "MT", 76, "Mato Grosso" },
                { 52, "GO", 76, "Goiás" },
                { 53, "DF", 76, "Distrito Federal" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_CountryId",
            table: "BusinessUnits",
            column: "CountryId");

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_StateId",
            table: "BusinessUnits",
            column: "StateId");

        migrationBuilder.CreateIndex(
            name: "IX_Countries_Code",
            table: "Countries",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_States_CountryId_Code",
            table: "States",
            columns: new[] { "CountryId", "Code" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_BusinessUnits_Countries_CountryId",
            table: "BusinessUnits",
            column: "CountryId",
            principalTable: "Countries",
            principalColumn: "CountryId",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_BusinessUnits_States_StateId",
            table: "BusinessUnits",
            column: "StateId",
            principalTable: "States",
            principalColumn: "StateId",
            onDelete: ReferentialAction.Restrict);

            // Converte a sigla já gravada antes de apagar a coluna antiga.
        migrationBuilder.Sql(@"
                UPDATE u SET u.StateId = s.StateId, u.CountryId = s.CountryId
                FROM BusinessUnits u JOIN States s ON s.Code = u.State AND s.CountryId = 76;");

        migrationBuilder.DropColumn(
            name: "State",
            table: "BusinessUnits");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "State",
            table: "BusinessUnits",
            type: "nvarchar(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.Sql(@"
                UPDATE u SET u.State = s.Code
                FROM BusinessUnits u JOIN States s ON s.StateId = u.StateId;");

        migrationBuilder.DropForeignKey(
            name: "FK_BusinessUnits_Countries_CountryId",
            table: "BusinessUnits");

        migrationBuilder.DropForeignKey(
            name: "FK_BusinessUnits_States_StateId",
            table: "BusinessUnits");

        migrationBuilder.DropTable(
            name: "States");

        migrationBuilder.DropTable(
            name: "Countries");

        migrationBuilder.DropIndex(
            name: "IX_BusinessUnits_CountryId",
            table: "BusinessUnits");

        migrationBuilder.DropIndex(
            name: "IX_BusinessUnits_StateId",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "CountryId",
            table: "BusinessUnits");

        migrationBuilder.DropColumn(
            name: "StateId",
            table: "BusinessUnits");

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"),
            column: "State",
            value: null);

        migrationBuilder.UpdateData(
            table: "BusinessUnits",
            keyColumn: "UnitId",
            keyValue: new Guid("7af24cb9-25e1-4131-8d89-4184a752e6fd"),
            column: "State",
            value: null);
    }
}
