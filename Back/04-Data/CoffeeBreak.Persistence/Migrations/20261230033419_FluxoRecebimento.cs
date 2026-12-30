using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230033419_FluxoRecebimento : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "ActorUserId",
            table: "OrderApprovalHistory",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.AddColumn<bool>(
            name: "OnBehalfOfSupplier",
            table: "OrderApprovalHistory",
            type: "bit",
            nullable: false,
            defaultValue: false);

        // Um perfil criado à mão com o mesmo nome é substituído pelo de fábrica: sai antes, pelo índice único.
        migrationBuilder.Sql("""
            SELECT RoleId AS OldId,
                   CASE Name WHEN N'Facilities' THEN CAST('7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03' AS uniqueidentifier)
                             ELSE CAST('7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04' AS uniqueidentifier) END AS NewId
            INTO #ReplacedRoles
            FROM Roles
            WHERE IsDeleted = 0 AND Name IN (N'Facilities', N'Coffee Break Recebimento');

            UPDATE r SET IsDeleted = 1, IsActive = 0, DeletedAt = GETUTCDATE()
            FROM Roles r JOIN #ReplacedRoles x ON x.OldId = r.RoleId;
            """);

        migrationBuilder.InsertData(
            table: "Roles",
            columns: new[] { "RoleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "IsActive", "IsDeleted", "IsSystem", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Administra o módulo Coffee Break.", true, false, true, "Facilities", null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Confirma a entrega dos pedidos.", true, false, true, "Coffee Break Recebimento", null, null }
            });

        migrationBuilder.InsertData(
            table: "SecurityActions",
            columns: new[] { "SecurityActionId", "Description", "Name" },
            values: new object[] { 7, "Confirmar o recebimento", "Receive" });

        migrationBuilder.InsertData(
            table: "Privileges",
            columns: new[] { "PrivilegeId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "IsActive", "IsDeleted", "ResourceId", "RoleId", "ScopeId", "SecurityActionId", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000101"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000102"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000103"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000104"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000105"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000106"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 6, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000107"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 7, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000108"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000109"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000110"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000111"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000112"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000113"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000114"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000115"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000116"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000117"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000118"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000119"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000120"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000121"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000122"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000123"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000124"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000125"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000126"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000127"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000128"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000129"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000130"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000131"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000132"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000133"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000134"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000135"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000136"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 4, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000137"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000138"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000139"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000140"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 3, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000141"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), 4, 5, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000142"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"), 1, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000143"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"), 1, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000144"), new DateTime(2026, 12, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"), 1, 7, null, null }
            });

        // Usuários e permissões do perfil substituído passam para o de fábrica.
        migrationBuilder.Sql("""
            UPDATE u SET RoleId = x.NewId
            FROM UserRoles u JOIN #ReplacedRoles x ON x.OldId = u.RoleId;

            UPDATE p SET RoleId = x.NewId
            FROM Privileges p JOIN #ReplacedRoles x ON x.OldId = p.RoleId
            WHERE NOT EXISTS (SELECT 1 FROM Privileges n WHERE n.RoleId = x.NewId
                AND n.ResourceId = p.ResourceId AND n.SecurityActionId = p.SecurityActionId);

            DELETE p FROM Privileges p JOIN #ReplacedRoles x ON x.OldId = p.RoleId;

            DROP TABLE #ReplacedRoles;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000101"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000102"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000103"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000104"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000105"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000106"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000107"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000108"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000109"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000110"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000111"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000112"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000113"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000114"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000115"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000116"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000117"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000118"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000119"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000120"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000121"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000122"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000123"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000124"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000125"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000126"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000127"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000128"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000129"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000130"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000131"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000132"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000133"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000134"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000135"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000136"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000137"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000138"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000139"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000140"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000141"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000142"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000143"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000144"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"));

        migrationBuilder.DeleteData(
            table: "SecurityActions",
            keyColumn: "SecurityActionId",
            keyValue: 7);

        migrationBuilder.DropColumn(
            name: "OnBehalfOfSupplier",
            table: "OrderApprovalHistory");

        migrationBuilder.AlterColumn<Guid>(
            name: "ActorUserId",
            table: "OrderApprovalHistory",
            type: "uniqueidentifier",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);
    }
}
