using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20270101181703_HistoricoDoUsuario : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserHistory",
            columns: table => new
            {
                UserHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<int>(type: "int", nullable: false),
                PreviousData = table.Column<string>(type: "nvarchar(max)", nullable: false),
                NewData = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ChangedFields = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserHistory", x => x.UserHistoryId);
                table.ForeignKey(
                    name: "FK_UserHistory_Users_ChangedBy",
                    column: x => x.ChangedBy,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserHistory_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserHistory_ChangedBy",
            table: "UserHistory",
            column: "ChangedBy");

        migrationBuilder.CreateIndex(
            name: "IX_UserHistory_UserId_Version",
            table: "UserHistory",
            columns: new[] { "UserId", "Version" },
            unique: true);

        // O histórico só recebe inclusões, também fora da aplicação. A eliminação por exigência da LGPD depende de um
        // administrador do banco desativar o trigger.
        migrationBuilder.Sql(
            "EXEC(N'CREATE TRIGGER TR_UserHistory_SomenteLeitura ON UserHistory INSTEAD OF UPDATE, DELETE AS " +
            "THROW 51000, N''O histórico não pode ser alterado nem excluído.'', 1;')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UserHistory");
    }
}
