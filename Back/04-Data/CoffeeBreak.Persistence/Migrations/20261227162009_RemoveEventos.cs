using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227162009_RemoveEventos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000007"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000008"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"));

        migrationBuilder.DeleteData(
            table: "Modules",
            keyColumn: "ModuleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550003"));
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "Modules",
            columns: new[] { "ModuleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550003"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Cadastro de eventos.", 1, "event", true, false, "Eventos", null, null });

        migrationBuilder.InsertData(
            table: "Resources",
            columns: new[] { "ResourceId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "IsFeatureEnabled", "IsMenu", "ModuleId", "Name", "ParentId", "UpdatedAt", "UpdatedById", "Url" },
            values: new object[] { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "calendar_month", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550003"), "Eventos", null, null, null, "/events" });

        migrationBuilder.InsertData(
            table: "Privileges",
            columns: new[] { "PrivilegeId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "IsActive", "IsDeleted", "ResourceId", "RoleId", "ScopeId", "SecurityActionId", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000007"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000008"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 2, null, null }
            });
    }
}
