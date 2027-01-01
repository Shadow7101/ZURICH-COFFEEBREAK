using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230212919_AuditoriaDosItens : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "CreatedAt",
            table: "OrderItems",
            type: "datetime",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "CreatedById",
            table: "OrderItems",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "DeletedAt",
            table: "OrderItems",
            type: "datetime",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "DeletedById",
            table: "OrderItems",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "OrderItems",
            type: "BIT",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsDeleted",
            table: "OrderItems",
            type: "BIT",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<byte[]>(
            name: "RowVersion",
            table: "OrderItems",
            type: "rowversion",
            rowVersion: true,
            nullable: false,
            defaultValue: new byte[0]);

        migrationBuilder.AddColumn<DateTime>(
            name: "UpdatedAt",
            table: "OrderItems",
            type: "datetime",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "UpdatedById",
            table: "OrderItems",
            type: "uniqueidentifier",
            nullable: true);

        // Os itens já gravados herdam a autoria e a data de criação do pedido.
        migrationBuilder.Sql(
            "UPDATE i SET i.CreatedAt = o.CreatedAt, i.CreatedById = o.CreatedById " +
            "FROM OrderItems i INNER JOIN Orders o ON o.OrderId = i.OrderId;");

        migrationBuilder.AlterColumn<DateTime>(
            name: "CreatedAt",
            table: "OrderItems",
            type: "datetime",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime",
            oldNullable: true);

        migrationBuilder.AlterColumn<Guid>(
            name: "CreatedById",
            table: "OrderItems",
            type: "uniqueidentifier",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_CreatedById",
            table: "OrderItems",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_DeletedById",
            table: "OrderItems",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_UpdatedById",
            table: "OrderItems",
            column: "UpdatedById");

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Users_CreatedById",
            table: "OrderItems",
            column: "CreatedById",
            principalTable: "Users",
            principalColumn: "UserId",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Users_DeletedById",
            table: "OrderItems",
            column: "DeletedById",
            principalTable: "Users",
            principalColumn: "UserId",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Users_UpdatedById",
            table: "OrderItems",
            column: "UpdatedById",
            principalTable: "Users",
            principalColumn: "UserId",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Users_CreatedById",
            table: "OrderItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Users_DeletedById",
            table: "OrderItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Users_UpdatedById",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_CreatedById",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_DeletedById",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_OrderItems_UpdatedById",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "CreatedAt",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "CreatedById",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "DeletedAt",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "DeletedById",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "IsActive",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "IsDeleted",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "RowVersion",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "UpdatedAt",
            table: "OrderItems");

        migrationBuilder.DropColumn(
            name: "UpdatedById",
            table: "OrderItems");
    }
}
