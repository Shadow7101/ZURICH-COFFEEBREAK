using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226213007_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Scopes",
            columns: table => new
            {
                ScopeId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Scopes", x => x.ScopeId);
            });

        migrationBuilder.CreateTable(
            name: "SecurityActions",
            columns: table => new
            {
                SecurityActionId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SecurityActions", x => x.SecurityActionId);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Email = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                MustChangePassword = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                Position = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                FailedLoginAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                LockoutEnd = table.Column<DateTime>(type: "datetime", nullable: true),
                LastLoginAt = table.Column<DateTime>(type: "datetime", nullable: true),
                SecurityStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWID()"),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.UserId);
                table.ForeignKey(
                    name: "FK_Users_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Users_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Users_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BusinessUnits",
            columns: table => new
            {
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BusinessUnits", x => x.UnitId);
                table.ForeignKey(
                    name: "FK_BusinessUnits_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BusinessUnits_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BusinessUnits_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Modules",
            columns: table => new
            {
                ModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Icon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Modules", x => x.ModuleId);
                table.ForeignKey(
                    name: "FK_Modules_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Modules_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Modules_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Roles",
            columns: table => new
            {
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                IsSystem = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Roles", x => x.RoleId);
                table.ForeignKey(
                    name: "FK_Roles_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Roles_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Roles_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserTokens",
            columns: table => new
            {
                UserTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<byte>(type: "tinyint", nullable: false),
                TokenHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                FailedAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CreatedByIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserTokens", x => x.UserTokenId);
                table.ForeignKey(
                    name: "FK_UserTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Teams",
            columns: table => new
            {
                TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Teams", x => x.TeamId);
                table.ForeignKey(
                    name: "FK_Teams_BusinessUnits_UnitId",
                    column: x => x.UnitId,
                    principalTable: "BusinessUnits",
                    principalColumn: "UnitId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Teams_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Teams_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Teams_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserUnits",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserUnits", x => new { x.UserId, x.UnitId });
                table.ForeignKey(
                    name: "FK_UserUnits_BusinessUnits_UnitId",
                    column: x => x.UnitId,
                    principalTable: "BusinessUnits",
                    principalColumn: "UnitId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserUnits_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserUnits_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Resources",
            columns: table => new
            {
                ResourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ModuleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Url = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Icon = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                IsMenu = table.Column<bool>(type: "bit", nullable: false),
                IsFeatureEnabled = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Resources", x => x.ResourceId);
                table.ForeignKey(
                    name: "FK_Resources_Modules_ModuleId",
                    column: x => x.ModuleId,
                    principalTable: "Modules",
                    principalColumn: "ModuleId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Resources_Resources_ParentId",
                    column: x => x.ParentId,
                    principalTable: "Resources",
                    principalColumn: "ResourceId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Resources_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Resources_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Resources_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserRoles",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_UserRoles_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "RoleId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserRoles_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserRoles_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserTeams",
            columns: table => new
            {
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserTeams", x => new { x.UserId, x.TeamId });
                table.ForeignKey(
                    name: "FK_UserTeams_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserTeams_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserTeams_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Privileges",
            columns: table => new
            {
                PrivilegeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ResourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SecurityActionId = table.Column<int>(type: "int", nullable: false),
                ScopeId = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Privileges", x => x.PrivilegeId);
                table.ForeignKey(
                    name: "FK_Privileges_Resources_ResourceId",
                    column: x => x.ResourceId,
                    principalTable: "Resources",
                    principalColumn: "ResourceId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "RoleId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_Scopes_ScopeId",
                    column: x => x.ScopeId,
                    principalTable: "Scopes",
                    principalColumn: "ScopeId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_SecurityActions_SecurityActionId",
                    column: x => x.SecurityActionId,
                    principalTable: "SecurityActions",
                    principalColumn: "SecurityActionId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Privileges_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "Scopes",
            columns: new[] { "ScopeId", "Description", "Name" },
            values: new object[,]
            {
                { 1, "Apenas registros criados pelo usuário", "Own" },
                { 2, "Registros da mesma equipe", "Team" },
                { 3, "Registros da mesma unidade", "Unit" },
                { 4, "Todos os registros da empresa", "Tenant" }
            });

        migrationBuilder.InsertData(
            table: "SecurityActions",
            columns: new[] { "SecurityActionId", "Description", "Name" },
            values: new object[,]
            {
                { 1, "Listar registros", "List" },
                { 2, "Consultar um registro", "Read" },
                { 3, "Criar registros", "Create" },
                { 4, "Alterar registros", "Update" },
                { 5, "Excluir registros", "Delete" }
            });

        migrationBuilder.InsertData(
            table: "Users",
            columns: new[] { "UserId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Email", "FirstName", "IsActive", "IsDeleted", "LastLoginAt", "LastName", "LockoutEnd", "PasswordHash", "Position", "SecurityStamp", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "admin@br.zurich.com", "Administrador", true, false, new DateTime(2026, 12, 26, 8, 16, 48, 116, DateTimeKind.Unspecified).AddTicks(3995), "do Sistema", null, "PBKDF2$600000$V5e/cupS8MrRB2Kd+wWlbQ==$3e7HrKqJxKlpbYdi4WJko3fhCPYa02PyZtKtm2z5238=", "Administrador do Sistema", new Guid("285a92fc-7f2d-4d5d-b1ce-2623d544fafd"), new DateTime(2026, 12, 26, 1, 43, 44, 383, DateTimeKind.Unspecified).AddTicks(1959), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") });

        migrationBuilder.InsertData(
            table: "BusinessUnits",
            columns: new[] { "UnitId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "IsActive", "IsDeleted", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Unidade inicial do sistema.", true, false, "Unidade Administrativa", null, null },
                { new Guid("7af24cb9-25e1-4131-8d89-4184a752e6fd"), new DateTime(2026, 12, 26, 2, 10, 58, 711, DateTimeKind.Unspecified).AddTicks(7031), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "", true, false, "Teste", null, null }
            });

        migrationBuilder.InsertData(
            table: "Modules",
            columns: new[] { "ModuleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Usuários e estrutura da empresa.", 2, "settings", true, false, "Administração", null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Perfis, permissões e menu.", 3, "security", true, false, "Segurança", null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550003"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Cadastro de eventos.", 1, "event", true, false, "Eventos", null, null }
            });

        migrationBuilder.InsertData(
            table: "Roles",
            columns: new[] { "RoleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "IsActive", "IsDeleted", "IsSystem", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Acesso total ao sistema.", true, false, true, "Administrador", null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Acesso padrão ao sistema.", true, false, false, "Usuário", null, null }
            });

        migrationBuilder.InsertData(
            table: "Users",
            columns: new[] { "UserId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Email", "FirstName", "IsActive", "IsDeleted", "LastLoginAt", "LastName", "LockoutEnd", "PasswordHash", "Position", "SecurityStamp", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"), new DateTime(2026, 12, 26, 3, 0, 48, 573, DateTimeKind.Unspecified).AddTicks(5411), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "sergio.meirelhes@br.zurich.com", "Sergio", true, false, new DateTime(2026, 12, 26, 3, 32, 48, 726, DateTimeKind.Unspecified).AddTicks(2552), "Meirelhes", null, "PBKDF2$600000$Uz5Q/glrkhLFeGgxrTDu0Q==$tem6j4fNS3G9xtH0iieC1US11QYloikJgkO/n6p2fz4=", "Estivador", new Guid("525089b1-1fbb-4a6a-9933-8f97fd329525"), new DateTime(2026, 12, 26, 3, 33, 42, 134, DateTimeKind.Unspecified).AddTicks(2354), new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167") });

        migrationBuilder.InsertData(
            table: "Users",
            columns: new[] { "UserId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Email", "FirstName", "IsActive", "IsDeleted", "LastLoginAt", "LastName", "LockoutEnd", "MustChangePassword", "PasswordHash", "Position", "SecurityStamp", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), new DateTime(2026, 12, 26, 2, 1, 15, 978, DateTimeKind.Unspecified).AddTicks(5021), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "jose.silva@br.zurich.com", "José", true, false, null, "Silva Cardoso", null, true, "PBKDF2$600000$/Hy5dIfMkPl3lZ/vo7sjGA==$FqpdDHO/jhAqRJzLM9JkRrKutD6k6+QrQQycryIwvyU=", "Corretor de seguros", new Guid("283a9392-1123-4dd7-9679-5772062ccabf"), new DateTime(2026, 12, 26, 2, 58, 52, 112, DateTimeKind.Unspecified).AddTicks(9532), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") });

        migrationBuilder.InsertData(
            table: "Resources",
            columns: new[] { "ResourceId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "IsFeatureEnabled", "IsMenu", "ModuleId", "Name", "ParentId", "UpdatedAt", "UpdatedById", "Url" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "group", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Usuários", null, null, null, "/users" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000002"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "admin_panel_settings", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Perfis", null, null, null, "/roles" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000003"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "domain", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Unidades", null, null, null, "/units" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000004"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 3, "groups", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Equipes", null, new DateTime(2026, 12, 26, 3, 6, 6, 532, DateTimeKind.Unspecified).AddTicks(8105), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/teams" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000005"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 3, "widgets", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Módulos", null, null, null, "/modules" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000006"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 4, "account_tree", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Recursos", null, null, null, "/resources" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000007"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "lock", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Permissões", null, null, null, "/privileges" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000008"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 4, "apartment", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Empresas", null, new DateTime(2026, 12, 26, 3, 11, 34, 507, DateTimeKind.Unspecified).AddTicks(8629), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/tenants" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "calendar_month", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550003"), "Eventos", null, null, null, "/events" }
            });

        migrationBuilder.InsertData(
            table: "Teams",
            columns: new[] { "TeamId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "IsActive", "IsDeleted", "Name", "UnitId", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Equipe inicial do sistema.", true, false, "Equipe Administrativa", new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), null, null },
                { new Guid("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), new DateTime(2026, 12, 26, 2, 9, 47, 470, DateTimeKind.Unspecified).AddTicks(6886), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Teste", true, false, "Teste", new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), new DateTime(2026, 12, 26, 2, 10, 1, 637, DateTimeKind.Unspecified).AddTicks(6923), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") }
            });

        migrationBuilder.InsertData(
            table: "UserRoles",
            columns: new[] { "RoleId", "UserId", "CreatedAt", "CreatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"), new DateTime(2026, 12, 26, 3, 0, 49, 90, DateTimeKind.Unspecified).AddTicks(8241), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), new DateTime(2026, 12, 26, 2, 58, 8, 176, DateTimeKind.Unspecified).AddTicks(1552), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01"), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") }
            });

        migrationBuilder.InsertData(
            table: "UserUnits",
            columns: new[] { "UnitId", "UserId", "CreatedAt", "CreatedById" },
            values: new object[,]
            {
                { new Guid("7af24cb9-25e1-4131-8d89-4184a752e6fd"), new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"), new DateTime(2026, 12, 26, 3, 0, 49, 215, DateTimeKind.Unspecified).AddTicks(9391), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), new DateTime(2026, 12, 26, 2, 58, 8, 590, DateTimeKind.Unspecified).AddTicks(755), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), new DateTime(2026, 12, 26, 1, 50, 41, 20, DateTimeKind.Unspecified).AddTicks(3068), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") }
            });

        migrationBuilder.InsertData(
            table: "Privileges",
            columns: new[] { "PrivilegeId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "IsActive", "IsDeleted", "ResourceId", "RoleId", "ScopeId", "SecurityActionId", "UpdatedAt", "UpdatedById" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000001"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 2, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000002"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 2, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000003"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000003"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000004"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000003"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000005"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000004"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 2, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000006"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000004"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 2, 2, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000007"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 1, null, null },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000008"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000015"), new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), 3, 2, null, null }
            });

        migrationBuilder.InsertData(
            table: "Resources",
            columns: new[] { "ResourceId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "IsFeatureEnabled", "IsMenu", "ModuleId", "Name", "ParentId", "UpdatedAt", "UpdatedById", "Url" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000009"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "target", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Escopos", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000007"), new DateTime(2026, 12, 26, 3, 11, 56, 845, DateTimeKind.Unspecified).AddTicks(6443), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/scopes" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000010"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "bolt", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550002"), "Ações", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000007"), new DateTime(2026, 12, 26, 3, 12, 4, 740, DateTimeKind.Unspecified).AddTicks(3244), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/security-actions" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000011"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "how_to_reg", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Perfis do usuário", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new DateTime(2026, 12, 26, 3, 10, 33, 413, DateTimeKind.Unspecified).AddTicks(960), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/user-roles" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000012"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 3, "group_add", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Equipes do usuário", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new DateTime(2026, 12, 26, 3, 10, 49, 141, DateTimeKind.Unspecified).AddTicks(8745), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/user-teams" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000013"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "location_on", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Unidades do usuário", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new DateTime(2026, 12, 26, 3, 10, 41, 827, DateTimeKind.Unspecified).AddTicks(2682), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/user-units" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000014"), new DateTime(2026, 11, 22, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 4, "key", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550001"), "Tokens do usuário", new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000001"), new DateTime(2026, 12, 26, 3, 10, 58, 215, DateTimeKind.Unspecified).AddTicks(9040), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), "/user-tokens" }
            });

        migrationBuilder.InsertData(
            table: "UserTeams",
            columns: new[] { "TeamId", "UserId", "CreatedAt", "CreatedById" },
            values: new object[,]
            {
                { new Guid("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), new Guid("8fefd910-01b1-41bd-81a9-05f6396eb167"), new DateTime(2026, 12, 26, 3, 0, 49, 432, DateTimeKind.Unspecified).AddTicks(3192), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), new DateTime(2026, 12, 26, 2, 58, 8, 790, DateTimeKind.Unspecified).AddTicks(65), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), new Guid("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), new DateTime(2026, 12, 26, 2, 58, 8, 922, DateTimeKind.Unspecified).AddTicks(8768), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), new DateTime(2026, 12, 26, 1, 50, 44, 666, DateTimeKind.Unspecified).AddTicks(196), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45") }
            });

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_CreatedById",
            table: "BusinessUnits",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_DeletedById",
            table: "BusinessUnits",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_Name",
            table: "BusinessUnits",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_BusinessUnits_UpdatedById",
            table: "BusinessUnits",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Modules_CreatedById",
            table: "Modules",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Modules_DeletedById",
            table: "Modules",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Modules_UpdatedById",
            table: "Modules",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_CreatedById",
            table: "Privileges",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_DeletedById",
            table: "Privileges",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_ResourceId",
            table: "Privileges",
            column: "ResourceId");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_RoleId_ResourceId_SecurityActionId",
            table: "Privileges",
            columns: new[] { "RoleId", "ResourceId", "SecurityActionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_ScopeId",
            table: "Privileges",
            column: "ScopeId");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_SecurityActionId",
            table: "Privileges",
            column: "SecurityActionId");

        migrationBuilder.CreateIndex(
            name: "IX_Privileges_UpdatedById",
            table: "Privileges",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_CreatedById",
            table: "Resources",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_DeletedById",
            table: "Resources",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_ModuleId",
            table: "Resources",
            column: "ModuleId");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_ParentId",
            table: "Resources",
            column: "ParentId");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_UpdatedById",
            table: "Resources",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Resources_Url",
            table: "Resources",
            column: "Url",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Roles_CreatedById",
            table: "Roles",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Roles_DeletedById",
            table: "Roles",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Roles_Name",
            table: "Roles",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Roles_UpdatedById",
            table: "Roles",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Teams_CreatedById",
            table: "Teams",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Teams_DeletedById",
            table: "Teams",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Teams_UnitId_Name",
            table: "Teams",
            columns: new[] { "UnitId", "Name" },
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Teams_UpdatedById",
            table: "Teams",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_CreatedById",
            table: "UserRoles",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_RoleId",
            table: "UserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "IX_Users_CreatedById",
            table: "Users",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Users_DeletedById",
            table: "Users",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Users_UpdatedById",
            table: "Users",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_UserTeams_CreatedById",
            table: "UserTeams",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_UserTeams_TeamId",
            table: "UserTeams",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_UserTokens_TokenHash",
            table: "UserTokens",
            column: "TokenHash");

        migrationBuilder.CreateIndex(
            name: "IX_UserTokens_UserId_Type_RevokedAt",
            table: "UserTokens",
            columns: new[] { "UserId", "Type", "RevokedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_UserUnits_CreatedById",
            table: "UserUnits",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_UserUnits_UnitId",
            table: "UserUnits",
            column: "UnitId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Privileges");

        migrationBuilder.DropTable(
            name: "UserRoles");

        migrationBuilder.DropTable(
            name: "UserTeams");

        migrationBuilder.DropTable(
            name: "UserTokens");

        migrationBuilder.DropTable(
            name: "UserUnits");

        migrationBuilder.DropTable(
            name: "Resources");

        migrationBuilder.DropTable(
            name: "Scopes");

        migrationBuilder.DropTable(
            name: "SecurityActions");

        migrationBuilder.DropTable(
            name: "Roles");

        migrationBuilder.DropTable(
            name: "Teams");

        migrationBuilder.DropTable(
            name: "Modules");

        migrationBuilder.DropTable(
            name: "BusinessUnits");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
