using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270102003026_SituacaoDePaisesEEstados : Migration
{
    /// <summary>Tudo o que já existe nasce habilitado, também o incluído fora do seed.</summary>
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "States",
            type: "bit",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Countries",
            type: "bit",
            nullable: false,
            defaultValue: true);

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "States");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "Countries");
    }
}
