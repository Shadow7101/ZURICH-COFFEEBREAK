using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227175437_ModuloLocalidades : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "Modules",
            columns: new[] { "ModuleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550004"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Países e estados.", 4, "public", true, false, "Localidades", null, null });

        migrationBuilder.InsertData(
            table: "Resources",
            columns: new[] { "ResourceId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "IsFeatureEnabled", "IsMenu", "ModuleId", "Name", "ParentId", "UpdatedAt", "UpdatedById", "Url" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000016"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "public", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550004"), "Países", null, null, null, "/countries" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000017"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "map", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550004"), "Estados", null, null, null, "/states" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000016"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000017"));

        migrationBuilder.DeleteData(
            table: "Modules",
            keyColumn: "ModuleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550004"));
    }
}
