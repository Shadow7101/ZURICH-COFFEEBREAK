using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101234752_ImportacaoDeProdutos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductImports",
            columns: table => new
            {
                ProductImportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AppliedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                FileHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                Content = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                Result = table.Column<string>(type: "nvarchar(max)", nullable: false),
                NewCount = table.Column<int>(type: "int", nullable: false),
                UpdatedCount = table.Column<int>(type: "int", nullable: false),
                UnchangedCount = table.Column<int>(type: "int", nullable: false),
                InvalidCount = table.Column<int>(type: "int", nullable: false),
                DuplicateCount = table.Column<int>(type: "int", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductImports", x => x.ProductImportId);
                table.ForeignKey(
                    name: "FK_ProductImports_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "SupplierId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProductImports_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProductImports_CreatedById",
            table: "ProductImports",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_ProductImports_SupplierId_AppliedAt",
            table: "ProductImports",
            columns: new[] { "SupplierId", "AppliedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductImports_SupplierId_FileHash",
            table: "ProductImports",
            columns: new[] { "SupplierId", "FileHash" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProductImports");
    }
}
