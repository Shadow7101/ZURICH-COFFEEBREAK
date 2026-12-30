using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230043345_PerfisDoCoffeeBreak : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"),
            column: "Description",
            value: "[Sistema] - Usuário genérico que provavelmente não será utilizado.");

        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"),
            column: "Description",
            value: "[Coffee Break] Facilities são os administradores do módulo Coffee Break.");

        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"),
            column: "Description",
            value: "[Coffee Break] Papel que define quem recebe a mercadoria dos pedidos para os eventos");

        // Bases em uso podem já ter estes perfis, criados pelas telas: só entra o que falta.
        // Um perfil com o mesmo nome e outro Id é substituído pelo do seed, pelo índice único.
        migrationBuilder.Sql("""
            DECLARE @Ceco uniqueidentifier = '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', @Fornecedor uniqueidentifier = '54a0d19e-f832-41db-867c-b61c96ccda65';
            DECLARE @Admin uniqueidentifier = 'da304dc7-e3fd-49e2-81c6-697a414ede45';
            DECLARE @Data datetime2 = '2026-12-27T22:59:20.043';

            DECLARE @Replaced TABLE (OldId uniqueidentifier, NewId uniqueidentifier);
            INSERT INTO @Replaced
            SELECT RoleId, CASE Name WHEN N'CECO' THEN @Ceco ELSE @Fornecedor END
            FROM Roles
            WHERE IsDeleted = 0 AND Name IN (N'CECO', N'Fornecedor') AND RoleId NOT IN (@Ceco, @Fornecedor);

            UPDATE r SET IsDeleted = 1, IsActive = 0, DeletedAt = GETUTCDATE()
            FROM Roles r JOIN @Replaced x ON x.OldId = r.RoleId;

            INSERT INTO Roles (RoleId, Name, Description, IsSystem, CreatedAt, CreatedById, IsDeleted, IsActive)
            SELECT s.RoleId, s.Name, s.Description, 0, @Data, @Admin, 0, 1
            FROM (VALUES
                (@Ceco, N'CECO', N'[Coffee Break] Aprovador CECO é que aprova os pedidos em status de aguardando CECO'),
                (@Fornecedor, N'Fornecedor', N'[Coffee Break] Fornecedor  →  Usuário externo associado a um fornecedor de produtos do Coffee Break' + NCHAR(10) + N'Mantém seus produtos atualizados.' + NCHAR(10) + N'Aprova ou rejeita os pedidos do seu fornecedor.')
            ) s (RoleId, Name, Description)
            WHERE NOT EXISTS (SELECT 1 FROM Roles r WHERE r.RoleId = s.RoleId);

            DECLARE @Seed TABLE (PrivilegeId uniqueidentifier, RoleId uniqueidentifier, ResourceId uniqueidentifier, SecurityActionId int, ScopeId int);
            INSERT INTO @Seed VALUES
                ('7a1f0c52-3b9d-4e6a-8c41-505200000145', '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03', '7a1f0c52-3b9d-4e6a-8c41-524500000026', 1, 4),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000146', '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03', '7a1f0c52-3b9d-4e6a-8c41-524500000026', 2, 4),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000147', '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03', '7a1f0c52-3b9d-4e6a-8c41-524500000026', 3, 4),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000148', '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03', '7a1f0c52-3b9d-4e6a-8c41-524500000026', 4, 4),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000149', '7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03', '7a1f0c52-3b9d-4e6a-8c41-524500000026', 5, 4),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000201', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000022', 1, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000202', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000022', 2, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000203', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000023', 1, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000204', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000023', 2, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000205', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000021', 1, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000206', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000021', 2, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000207', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 1, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000208', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 2, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000209', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 6, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000210', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 1, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000211', '7dbbd493-0f52-4864-86a8-c2a837ad8ef3', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 2, 2),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000301', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000022', 1, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000302', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000022', 2, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000303', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000023', 1, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000304', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000023', 2, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000305', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 1, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000306', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 2, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000307', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000018', 6, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000308', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 1, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000309', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 2, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000310', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 3, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000311', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000019', 4, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000312', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000020', 1, 1),
                ('7a1f0c52-3b9d-4e6a-8c41-505200000313', '54a0d19e-f832-41db-867c-b61c96ccda65', '7a1f0c52-3b9d-4e6a-8c41-524500000020', 2, 1);

            -- A permissão já concedida passa a ter o Id do seed, mantendo o escopo que está na base.
            UPDATE p SET PrivilegeId = s.PrivilegeId
            FROM Privileges p JOIN @Seed s
                ON s.RoleId = p.RoleId AND s.ResourceId = p.ResourceId AND s.SecurityActionId = p.SecurityActionId;

            INSERT INTO Privileges (PrivilegeId, RoleId, ResourceId, SecurityActionId, ScopeId, CreatedAt, CreatedById, IsDeleted, IsActive)
            SELECT s.PrivilegeId, s.RoleId, s.ResourceId, s.SecurityActionId, s.ScopeId, @Data, @Admin, 0, 1
            FROM @Seed s
            WHERE NOT EXISTS (SELECT 1 FROM Privileges p
                WHERE p.RoleId = s.RoleId AND p.ResourceId = s.ResourceId AND p.SecurityActionId = s.SecurityActionId);

            UPDATE u SET RoleId = x.NewId
            FROM UserRoles u JOIN @Replaced x ON x.OldId = u.RoleId;

            UPDATE p SET RoleId = x.NewId
            FROM Privileges p JOIN @Replaced x ON x.OldId = p.RoleId
            WHERE NOT EXISTS (SELECT 1 FROM Privileges n WHERE n.RoleId = x.NewId
                AND n.ResourceId = p.ResourceId AND n.SecurityActionId = p.SecurityActionId);

            DELETE p FROM Privileges p JOIN @Replaced x ON x.OldId = p.RoleId;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000145"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000146"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000147"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000148"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000149"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000201"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000202"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000203"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000204"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000205"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000206"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000207"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000208"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000209"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000210"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000211"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000301"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000302"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000303"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000304"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000305"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000306"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000307"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000308"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000309"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000310"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000311"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000312"));

        migrationBuilder.DeleteData(
            table: "Privileges",
            keyColumn: "PrivilegeId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-505200000313"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("54a0d19e-f832-41db-867c-b61c96ccda65"));

        migrationBuilder.DeleteData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7dbbd493-0f52-4864-86a8-c2a837ad8ef3"));

        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"),
            column: "Description",
            value: "Acesso padrão ao sistema.");

        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"),
            column: "Description",
            value: "Administra o módulo Coffee Break.");

        migrationBuilder.UpdateData(
            table: "Roles",
            keyColumn: "RoleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"),
            column: "Description",
            value: "Confirma a entrega dos pedidos.");
    }
}
