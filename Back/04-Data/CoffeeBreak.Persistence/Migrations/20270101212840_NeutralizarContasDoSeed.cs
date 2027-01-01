using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoffeeBreak.Persistence.Migrations;

/// <summary>
/// Retira as senhas gravadas pelo seed. As contas são reconhecidas pela impressão digital (SHA-256) do hash original,
/// para o hash não voltar ao código; quem já trocou a senha não é alterado.
/// </summary>
public partial class _20270101212840_NeutralizarContasDoSeed : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DECLARE @contas TABLE (UserId uniqueidentifier PRIMARY KEY, Exemplo bit NOT NULL);

            -- Sem senha (banco novo) ou ainda com a senha que veio no seed.
            INSERT INTO @contas (UserId, Exemplo)
            SELECT u.UserId, s.Exemplo
            FROM Users u
            JOIN (VALUES
                (CAST('da304dc7-e3fd-49e2-81c6-697a414ede45' AS uniqueidentifier), CAST(0 AS bit), 0x5CAB6B5D283CE8E940CE7973DE7FD3FFE2C4D6FD0BD4432EE36863A2959A9E24),
                (CAST('8fefd910-01b1-41bd-81a9-05f6396eb167' AS uniqueidentifier), CAST(1 AS bit), 0xA4F53C4AC7ABB02023CDD43E536C4D4FB82BF4855BAC39C0163CD04211EA0048),
                (CAST('a09cd386-df7d-41df-8641-d4eea3f7ef3a' AS uniqueidentifier), CAST(1 AS bit), 0xDEB96AF600493BC28E7701EEA442DC722312E30E7B5E74F341F96C0F22C7991E)
            ) AS s (UserId, Exemplo, Digital) ON s.UserId = u.UserId
            WHERE u.PasswordHash = N'' OR HASHBYTES('SHA2_256', u.PasswordHash) = s.Digital;

            UPDATE t SET RevokedAt = SYSUTCDATETIME()
            FROM UserTokens t JOIN @contas c ON c.UserId = t.UserId
            WHERE t.RevokedAt IS NULL;

            UPDATE u SET PasswordHash = N'', SecurityStamp = NEWID()
            FROM Users u JOIN @contas c ON c.UserId = u.UserId;

            -- Contas de exemplo: excluídas logicamente (os registros que apontam para elas continuam válidos).
            DELETE v FROM UserRoles v JOIN @contas c ON c.UserId = v.UserId WHERE c.Exemplo = 1;
            DELETE v FROM UserUnits v JOIN @contas c ON c.UserId = v.UserId WHERE c.Exemplo = 1;
            DELETE v FROM UserTeams v JOIN @contas c ON c.UserId = v.UserId WHERE c.Exemplo = 1;

            UPDATE u SET IsActive = 0, IsDeleted = 1, DeletedAt = SYSUTCDATETIME()
            FROM Users u JOIN @contas c ON c.UserId = u.UserId
            WHERE c.Exemplo = 1 AND u.IsDeleted = 0;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Sem volta: as senhas retiradas não são regravadas.
    }
}
