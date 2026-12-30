// Gerado a partir do banco ProEventos. Não inclui tokens de sessão.
// Atenção: os hashes de senha abaixo são dados de origem; use somente em ambiente controlado.
using System;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Seed;

public static class Security
{
    public static User[] Users =>
    [
        new User { Id = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), FirstName = "Administrador", LastName = "do Sistema", Email = "admin@br.zurich.com", PasswordHash = "PBKDF2$600000$V5e/cupS8MrRB2Kd+wWlbQ==$3e7HrKqJxKlpbYdi4WJko3fhCPYa02PyZtKtm2z5238=", MustChangePassword = false, Position = "Administrador do Sistema", FailedLoginAttempts = 0, LockoutEnd = null, LastLoginAt = DateTime.Parse("2026-12-26T08:16:48.1163995", System.Globalization.CultureInfo.InvariantCulture), SecurityStamp = Guid.Parse("285a92fc-7f2d-4d5d-b1ce-2623d544fafd"), CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = DateTime.Parse("2026-12-26T01:43:44.3831959", System.Globalization.CultureInfo.InvariantCulture), UpdatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new User { Id = Guid.Parse("8fefd910-01b1-41bd-81a9-05f6396eb167"), FirstName = "Sergio", LastName = "Meirelhes", Email = "sergio.meirelhes@br.zurich.com", PasswordHash = "PBKDF2$600000$Uz5Q/glrkhLFeGgxrTDu0Q==$tem6j4fNS3G9xtH0iieC1US11QYloikJgkO/n6p2fz4=", MustChangePassword = false, Position = "Estivador", FailedLoginAttempts = 0, LockoutEnd = null, LastLoginAt = DateTime.Parse("2026-12-26T03:32:48.7262552", System.Globalization.CultureInfo.InvariantCulture), SecurityStamp = Guid.Parse("525089b1-1fbb-4a6a-9933-8f97fd329525"), CreatedAt = DateTime.Parse("2026-12-26T03:00:48.5735411", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = DateTime.Parse("2026-12-26T03:33:42.1342354", System.Globalization.CultureInfo.InvariantCulture), UpdatedById = Guid.Parse("8fefd910-01b1-41bd-81a9-05f6396eb167"), DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new User { Id = Guid.Parse("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), FirstName = "José", LastName = "Silva Cardoso", Email = "jose.silva@br.zurich.com", PasswordHash = "PBKDF2$600000$/Hy5dIfMkPl3lZ/vo7sjGA==$FqpdDHO/jhAqRJzLM9JkRrKutD6k6+QrQQycryIwvyU=", MustChangePassword = true, Position = "Corretor de seguros", FailedLoginAttempts = 0, LockoutEnd = null, LastLoginAt = null, SecurityStamp = Guid.Parse("283a9392-1123-4dd7-9679-5772062ccabf"), CreatedAt = DateTime.Parse("2026-12-26T02:01:15.9785021", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = DateTime.Parse("2026-12-26T02:58:52.1129532", System.Globalization.CultureInfo.InvariantCulture), UpdatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
    ];

    public static Role[] Roles =>
    [
        new Role { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01"), Name = "Administrador", Description = "Acesso total ao sistema.", IsSystem = true, CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Role { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), Name = "Usuário", Description = "[Sistema] - Usuário genérico que provavelmente não será utilizado.", IsSystem = false, CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Role { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03"), Name = "Facilities", Description = "[Coffee Break] Facilities são os administradores do módulo Coffee Break.", IsSystem = true, CreatedAt = DateTime.Parse("2026-12-30T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Role { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04"), Name = "CB Recebimento", Description = "[Coffee Break] Papel que define quem recebe a mercadoria dos pedidos para os eventos", IsSystem = true, CreatedAt = DateTime.Parse("2026-12-30T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Role { Id = Guid.Parse("7dbbd493-0f52-4864-86a8-c2a837ad8ef3"), Name = "CECO", Description = "[Coffee Break] Aprovador CECO é que aprova os pedidos em status de aguardando CECO", IsSystem = false, CreatedAt = DateTime.Parse("2026-12-27T22:59:20.0430000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Role { Id = Guid.Parse("54a0d19e-f832-41db-867c-b61c96ccda65"), Name = "Fornecedor", Description = "[Coffee Break] Fornecedor  →  Usuário externo associado a um fornecedor de produtos do Coffee Break\nMantém seus produtos atualizados.\nAprova ou rejeita os pedidos do seu fornecedor.", IsSystem = false, CreatedAt = DateTime.Parse("2026-12-27T22:59:20.0430000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
    ];

    public static Unit[] Units =>
    [
        new Unit { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), Name = "Unidade Administrativa", Description = "Unidade inicial do sistema.", CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Unit { Id = Guid.Parse("7af24cb9-25e1-4131-8d89-4184a752e6fd"), Name = "Teste", Description = "", CreatedAt = DateTime.Parse("2026-12-26T02:10:58.7117031", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
    ];

    public static Team[] Teams =>
    [
        new Team { Id = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), Name = "Equipe Administrativa", Description = "Equipe inicial do sistema.", UnitId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = null, UpdatedById = null, DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
        new Team { Id = Guid.Parse("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), Name = "Teste", Description = "Teste", UnitId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), CreatedAt = DateTime.Parse("2026-12-26T02:09:47.4706886", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UpdatedAt = DateTime.Parse("2026-12-26T02:10:01.6376923", System.Globalization.CultureInfo.InvariantCulture), UpdatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), DeletedAt = null, DeletedById = null, IsDeleted = false, IsActive = true },
    ];

    public static UserRole[] UserRoles =>
    [
        new UserRole { UserId = Guid.Parse("8fefd910-01b1-41bd-81a9-05f6396eb167"), RoleId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), CreatedAt = DateTime.Parse("2026-12-26T03:00:49.0908241", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserRole { UserId = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), RoleId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01"), CreatedAt = DateTime.Parse("2026-11-22T00:00:00.0000000", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserRole { UserId = Guid.Parse("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), RoleId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02"), CreatedAt = DateTime.Parse("2026-12-26T02:58:08.1761552", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
    ];

    public static UserUnit[] UserUnits =>
    [
        new UserUnit { UserId = Guid.Parse("8fefd910-01b1-41bd-81a9-05f6396eb167"), UnitId = Guid.Parse("7af24cb9-25e1-4131-8d89-4184a752e6fd"), CreatedAt = DateTime.Parse("2026-12-26T03:00:49.2159391", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserUnit { UserId = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), UnitId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), CreatedAt = DateTime.Parse("2026-12-26T01:50:41.0203068", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserUnit { UserId = Guid.Parse("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), UnitId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01"), CreatedAt = DateTime.Parse("2026-12-26T02:58:08.5900755", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
    ];

    public static UserTeam[] UserTeams =>
    [
        new UserTeam { UserId = Guid.Parse("8fefd910-01b1-41bd-81a9-05f6396eb167"), TeamId = Guid.Parse("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), CreatedAt = DateTime.Parse("2026-12-26T03:00:49.4323192", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserTeam { UserId = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45"), TeamId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), CreatedAt = DateTime.Parse("2026-12-26T01:50:44.6660196", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserTeam { UserId = Guid.Parse("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), TeamId = Guid.Parse("7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01"), CreatedAt = DateTime.Parse("2026-12-26T02:58:08.7900065", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
        new UserTeam { UserId = Guid.Parse("a09cd386-df7d-41df-8641-d4eea3f7ef3a"), TeamId = Guid.Parse("ae60951e-d8c1-4192-a9a2-f2e5bc4279b7"), CreatedAt = DateTime.Parse("2026-12-26T02:58:08.9228768", System.Globalization.CultureInfo.InvariantCulture), CreatedById = Guid.Parse("da304dc7-e3fd-49e2-81c6-697a414ede45") },
    ];

}
