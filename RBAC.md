# RBAC: Autenticação, Autorização e Menus do CoffeeBreak

## 📋 Visão Geral

O CoffeeBreak usa um **controle de acesso baseado em perfis (RBAC) com escopos**, no modelo do Microsoft Dynamics CRM. Um perfil concede **ações** sobre **recursos**, e cada concessão tem um **alcance**: os próprios registros, os da equipe, os da unidade ou todos.

| Camada | Tecnologia |
|---|---|
| Backend | API REST em .NET 11 / ASP.NET Core |
| Persistência | EF Core sobre SQL Server, com exclusão lógica e auditoria |
| Autenticação | Sessão no servidor em cookie `__Host-session`, com proteção CSRF |
| Autorização | Perfil → Privilégio (recurso, ação, escopo) |
| Frontend | SPA em Angular 22 (standalone, signals, zoneless) |

Este documento descreve o comportamento **implementado**. O que parece falha ou pendência está reunido na [seção 17](#17--pontos-de-atenção).

## Sumário

1. [Conceitos](#1--conceitos)
2. [Arquitetura em camadas](#2--arquitetura-em-camadas)
3. [Modelo de dados](#3--modelo-de-dados)
4. [Esquema do banco](#4--esquema-do-banco)
5. [Autenticação](#5--autenticação)
6. [Sessões](#6--sessões)
7. [Proteção CSRF](#7--proteção-csrf)
8. [Autorização](#8--autorização)
9. [Alcance dos escopos](#9--alcance-dos-escopos)
10. [Regras contra escalada de privilégios](#10--regras-contra-escalada-de-privilégios)
11. [Construção dos menus](#11--construção-dos-menus)
12. [Frontend](#12--frontend)
13. [Seeds](#13--seeds)
14. [Referência dos endpoints](#14--referência-dos-endpoints)
15. [Como proteger uma nova funcionalidade](#15--como-proteger-uma-nova-funcionalidade)
16. [Testes](#16--testes)
17. [Pontos de atenção](#17--pontos-de-atenção)

---

## 1. 🧩 Conceitos

```
Usuário ──(UserRoles)──► Perfil ──► Privilégio ──► Recurso ──► Módulo
   │                                    │
   │                                    ├──► Ação   (List, Read, Create, Update, Delete)
   │                                    └──► Escopo (Own, Team, Unit, Tenant)
   │
   ├──(UserTeams)──► Equipe ──► Unidade
   └──(UserUnits)──► Unidade
```

| Conceito | Entidade | Para que serve |
|---|---|---|
| Usuário | `User` | Quem acessa. Pode ter vários perfis, equipes e unidades. |
| Perfil | `Role` | Conjunto de privilégios atribuído a usuários. |
| Módulo | `Module` | Agrupador do menu. |
| Recurso | `Resource` | Tela ou funcionalidade protegida, identificada pela `Url`. |
| Ação | `SecurityAction` | O que se faz no recurso. |
| Escopo | `Scope` | Até onde a ação alcança. |
| Privilégio | `Privilege` | Perfil + recurso + ação + escopo. É o centro do modelo. |
| Equipe e Unidade | `Team`, `Unit` | Definem quem são os "colegas" usados pelos escopos Team e Unit. |

Três princípios valem em todo o sistema:

- **Negado é o padrão.** Não existe privilégio negativo: sem concessão, não há acesso.
- **Quem autoriza é sempre a API.** Menu, rotas e botões do frontend só organizam a tela.
- **A autorização nunca é cacheada.** Revogar um privilégio vale na chamada seguinte.

Não há multiempresa: o escopo `Tenant` significa **todos os registros**.

---

## 2. 🏗️ Arquitetura em camadas

```
Back/
├── 01-FrontEnd/CoffeeBreak.API           Controllers, sessão, CSRF, e-mail, erros, Program.cs
├── 02-Application/CoffeeBreak.Application Autenticação, autorização, cache, DependencyInjection
├── 03-Domain/CoffeeBreak.Domain          Entidades, DTOs, interfaces, constantes, seed
├── 04-Data/CoffeeBreak.Persistence       DbContext, configurações EF, repositórios, migrations
└── 05-Tests/CoffeeBreak.Tests            xUnit (Unit e Integration)

Front/zurich-coffee-break/                SPA Angular
```

Dependências: `API → Application → (Persistence, Domain)` e `Persistence → Domain`. O Domain não referencia nenhum projeto.

### 2.1 Caminho de uma requisição

```
Requisição
  │
  ▼
UseExceptionHandler ─────── converte exceções em ProblemDetails
  ▼
UseCors ─────────────────── só as origens configuradas
  ▼
UseRateLimiter ──────────── limites por IP (429)
  ▼
UseAuthentication ───────── cookie → sessão conferida no banco
  ▼
CsrfMiddleware ──────────── origem + token (POST, PUT, PATCH, DELETE)
  ▼
UseAuthorization ────────── exige usuário; exige senha definitiva
  ▼
Controller ──────────────── valida o DTO (400)
  ▼
<Entidade>ServiceAuthorization ── privilégio, escopo e regras próprias
  ▼
CacheDecorator ──────────── dados em memória (nunca a autorização)
  ▼
GenericService → Repositório → SQL Server
```

### 2.2 A cadeia de decorators

Não há uma classe de serviço por entidade. O `AddCrud` monta a cadeia no registro de dependências:

```csharp
services.AddScoped<IGenericService<TRequest, TResponse, TShort, TKey>>(sp =>
{
    var database = new GenericService<TRequest, TResponse, TShort, TKey>(repository(sp));
    var cache = new CacheDecorator<TRequest, TResponse, TShort, TKey>(database, sp.GetRequiredService<DataCache>(), sessionData);
    return ActivatorUtilities.CreateInstance<TAuthorization>(sp, cache);
});
```

A autorização fica **do lado de fora do cache**: uma resposta cacheada só é entregue depois de o privilégio ter sido conferido no banco.

---

## 3. 🔑 Modelo de dados

### 3.1 BaseEntity

```csharp
public abstract class BaseEntity : IAuditableEntity
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedById { get; set; }
    public User? DeletedBy { get; set; }

    public bool IsDeleted { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];   // concorrência otimista
}
```

`CreatedById` não é só auditoria: é o que define o **dono** do registro nos escopos.

### 3.2 User

```csharp
public class User : BaseEntity
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string FullName => $"{FirstName} {LastName}".Trim();   // não é coluna
    public string Email { get; set; }              // único entre os não excluídos; nunca muda
    public string PasswordHash { get; set; }       // PBKDF2-SHA256
    public bool MustChangePassword { get; set; }   // senha temporária
    public string Position { get; set; }
    public string? MobilePhone { get; set; }       // opcional
    public DateOnly? BirthDate { get; set; }       // opcional
    public string? Cpf { get; set; }               // opcional, só os dígitos

    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }      // bloqueio por tentativas
    public DateTime? LastLoginAt { get; set; }
    public Guid SecurityStamp { get; set; }        // muda na troca de senha e no bloqueio
}
```

### 3.3 Role, Module, Resource e Privilege

```csharp
public class Role : BaseEntity
{
    public string Name { get; set; }        // único; "Administrador" é reservado
    public string? Description { get; set; }
    public bool IsSystem { get; set; }      // só o Administrador marca ou altera
}

public class Module : BaseEntity
{
    public string Name { get; set; }        // único: o menu agrupa por nome
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
}

public class Resource : BaseEntity
{
    public Guid ModuleId { get; set; }
    public Guid? ParentId { get; set; }     // hierarquia dentro do mesmo módulo
    public string Name { get; set; }
    public string Url { get; set; }         // chave da autorização e rota do frontend
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsMenu { get; set; } = true;            // aparece no menu?
    public bool IsFeatureEnabled { get; set; } = true;  // funcionalidade ligada?
}

public class Privilege : BaseEntity
{
    public Guid RoleId { get; set; }
    public Guid ResourceId { get; set; }
    public int SecurityActionId { get; set; }
    public int ScopeId { get; set; }
}
```

### 3.4 Ações e escopos

São catálogos com chave inteira, sem auditoria nem versão.

```csharp
public static class SecurityActionIds
{
    public const int List = 1, Read = 2, Create = 3, Update = 4, Delete = 5, Approve = 6, Receive = 7;
}

public static class ScopeIds
{
    public const int None = 0;   // não é gravado: é a ausência de privilégio
    public const int Own = 1, Team = 2, Unit = 3, Tenant = 4;
}
```

| Ação | Operação HTTP | Significado |
|---|---|---|
| 1 List | `GET /api/x` | Listar. Também decide se o recurso entra no menu. |
| 2 Read | `GET /api/x/{id}` | Consultar um registro. |
| 3 Create | `POST /api/x` | Criar. |
| 4 Update | `PUT /api/x/{id}` | Alterar. |
| 5 Delete | `DELETE /api/x/{id}` | Excluir. |
| 6 Approve | `POST /api/orders/{id}/approve` e `/reject` | Aprovar ou rejeitar. Só tem efeito em `/orders`. |
| 7 Receive | `POST /api/orders/{id}/receive` | Confirmar a entrega. Só tem efeito em `/orders`. |

### 3.5 Chaves dos recursos

```csharp
public static class ResourceKeys
{
    public const string Users = "/users", Roles = "/roles", Units = "/units", Teams = "/teams", Modules = "/modules",
        Resources = "/resources", Privileges = "/privileges", Scopes = "/scopes",
        SecurityActions = "/security-actions", UserRoles = "/user-roles", UserTeams = "/user-teams",
        UserUnits = "/user-units", UserTokens = "/user-tokens",
        Countries = "/countries", States = "/states", Holidays = "/holidays",
        Orders = "/orders", Products = "/products", Suppliers = "/suppliers", EventLocations = "/event-locations",
        Brands = "/brands", Categories = "/categories", SupplierUnits = "/supplier-units", SupplierUsers = "/supplier-users";
}
```

A `Url` liga quatro coisas: o privilégio gravado, a classe de autorização, o item de menu e a rota do Angular. Por isso a `Url` de um recurso do seed **não pode ser alterada**.

### 3.6 Vínculos

`UserRole`, `UserTeam` e `UserUnit` têm chave composta (`UserId` + o outro Id), guardam quem criou e quando, e são **apagados fisicamente**.

Os perfis podem ser classificados por **tags** (`RoleTags`, vínculo `RoleRoleTags`), os "chips" da tela. Elas **não entram no cálculo de permissões**: servem só para organizar e filtrar.

### 3.7 UserToken

Guarda sessões e códigos de recuperação.

```csharp
public class UserToken
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }          // nulo = sessão anônima
    public UserTokenType Type { get; set; }    // 1 Session, 2 PasswordReset
    public string TokenHash { get; set; }      // SHA-256; o valor em claro nunca é gravado
    public string? CsrfToken { get; set; }
    public Guid? SecurityStamp { get; set; }   // cópia do selo do usuário
    public DateTime? LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int FailedAttempts { get; set; }
    public string? CreatedByIp { get; set; }
}
```

---

## 4. 🗄️ Esquema do banco

DDL gerado a partir do modelo do EF Core. Para leitura, foram omitidas as chaves estrangeiras de auditoria (`CreatedById`, `UpdatedById`, `DeletedById` → `Users`) e os índices sobre elas.

As tabelas auditáveis (`Users`, `Roles`, `Modules`, `Resources`, `Privileges`, `Teams`, `BusinessUnits`) repetem este bloco, abreviado abaixo como `-- auditoria`:

```sql
    [CreatedAt]   datetime NOT NULL,
    [CreatedById] uniqueidentifier NOT NULL,
    [UpdatedAt]   datetime NULL,
    [UpdatedById] uniqueidentifier NULL,
    [DeletedAt]   datetime NULL,
    [DeletedById] uniqueidentifier NULL,
    [IsDeleted]   BIT NOT NULL,
    [IsActive]    BIT NOT NULL,
    [RowVersion]  rowversion NOT NULL
```

### 4.1 Identidade

```sql
CREATE TABLE [Users] (
    [UserId]              uniqueidentifier NOT NULL PRIMARY KEY,
    [FirstName]           nvarchar(80)  NOT NULL,
    [LastName]            nvarchar(80)  NOT NULL,
    [Email]               nvarchar(120) NOT NULL,
    [PasswordHash]        nvarchar(512) NOT NULL,
    [MustChangePassword]  bit NOT NULL DEFAULT 0,
    [Position]            nvarchar(80)  NOT NULL,
    [MobilePhone]         nvarchar(20)  NULL,
    [BirthDate]           date          NULL,
    [Cpf]                 nvarchar(11)  NULL,
    [FailedLoginAttempts] int NOT NULL DEFAULT 0,
    [LockoutEnd]          datetime NULL,
    [LastLoginAt]         datetime NULL,
    [SecurityStamp]       uniqueidentifier NOT NULL DEFAULT (NEWID())
    -- auditoria
);
CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]) WHERE [IsDeleted] = 0;

CREATE TABLE [UserHistory] (                 -- somente inclusão
    [UserHistoryId] uniqueidentifier NOT NULL PRIMARY KEY,
    [UserId]        uniqueidentifier NOT NULL REFERENCES [Users],
    [Version]       int NOT NULL,
    [PreviousData]  nvarchar(max) NOT NULL,
    [NewData]       nvarchar(max) NOT NULL,
    [ChangedFields] nvarchar(500) NOT NULL,
    [ChangedBy]     uniqueidentifier NOT NULL REFERENCES [Users],
    [ChangedAt]     datetime2 NOT NULL
);
CREATE UNIQUE INDEX [IX_UserHistory_UserId_Version] ON [UserHistory] ([UserId], [Version]);
CREATE INDEX [IX_UserHistory_ChangedBy] ON [UserHistory] ([ChangedBy]);
-- TR_UserHistory_SomenteLeitura: INSTEAD OF UPDATE, DELETE lança o erro 51000

CREATE TABLE [UserTokens] (
    [UserTokenId]    uniqueidentifier NOT NULL PRIMARY KEY,
    [UserId]         uniqueidentifier NULL REFERENCES [Users] ON DELETE CASCADE,
    [Type]           tinyint      NOT NULL,
    [TokenHash]      varchar(64)  NOT NULL,
    [CsrfToken]      varchar(64)  NULL,
    [SecurityStamp]  uniqueidentifier NULL,
    [LastUsedAt]     datetime2 NULL,
    [CreatedAt]      datetime2 NOT NULL,
    [ExpiresAt]      datetime2 NOT NULL,
    [RevokedAt]      datetime2 NULL,
    [FailedAttempts] int NOT NULL DEFAULT 0,
    [CreatedByIp]    nvarchar(45) NULL
);
CREATE INDEX [IX_UserTokens_TokenHash] ON [UserTokens] ([TokenHash]);
CREATE INDEX [IX_UserTokens_UserId_Type_RevokedAt] ON [UserTokens] ([UserId], [Type], [RevokedAt]);
```

### 4.2 Permissões e menu

```sql
CREATE TABLE [Roles] (
    [RoleId]      uniqueidentifier NOT NULL PRIMARY KEY,
    [Name]        nvarchar(80)  NOT NULL,
    [Description] nvarchar(255) NOT NULL,
    [IsSystem]    bit NOT NULL
    -- auditoria
);
CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]) WHERE [IsDeleted] = 0;

CREATE TABLE [Modules] (
    [ModuleId]     uniqueidentifier NOT NULL PRIMARY KEY,
    [Name]         nvarchar(80)  NOT NULL,
    [Description]  nvarchar(255) NOT NULL,
    [Icon]         nvarchar(50)  NOT NULL,
    [DisplayOrder] int NOT NULL
    -- auditoria
);

CREATE TABLE [Resources] (
    [ResourceId]       uniqueidentifier NOT NULL PRIMARY KEY,
    [ModuleId]         uniqueidentifier NOT NULL REFERENCES [Modules],
    [ParentId]         uniqueidentifier NULL REFERENCES [Resources],
    [Name]             nvarchar(256) NOT NULL,
    [Url]              nvarchar(256) NOT NULL,
    [Icon]             nvarchar(256) NULL,
    [DisplayOrder]     int NOT NULL,
    [IsMenu]           bit NOT NULL,
    [IsFeatureEnabled] bit NOT NULL
    -- auditoria
);
CREATE UNIQUE INDEX [IX_Resources_Url] ON [Resources] ([Url]) WHERE [IsDeleted] = 0;

CREATE TABLE [SecurityActions] (
    [SecurityActionId] int NOT NULL PRIMARY KEY,
    [Name]             nvarchar(100) NOT NULL,
    [Description]      nvarchar(256) NULL
);

CREATE TABLE [Scopes] (
    [ScopeId]     int NOT NULL PRIMARY KEY,
    [Name]        nvarchar(100) NOT NULL,
    [Description] nvarchar(256) NULL
);

CREATE TABLE [Privileges] (
    [PrivilegeId]      uniqueidentifier NOT NULL PRIMARY KEY,
    [RoleId]           uniqueidentifier NOT NULL REFERENCES [Roles],
    [ResourceId]       uniqueidentifier NOT NULL REFERENCES [Resources],
    [SecurityActionId] int NOT NULL REFERENCES [SecurityActions],
    [ScopeId]          int NOT NULL REFERENCES [Scopes]
    -- auditoria
);
CREATE UNIQUE INDEX [IX_Privileges_RoleId_ResourceId_SecurityActionId]
    ON [Privileges] ([RoleId], [ResourceId], [SecurityActionId]);
```

O índice único garante **um escopo por perfil, recurso e ação**.

### 4.3 Estrutura organizacional e vínculos

```sql
CREATE TABLE [BusinessUnits] (          -- entidade Unit
    [UnitId]      uniqueidentifier NOT NULL PRIMARY KEY,
    [Name]        nvarchar(80)  NOT NULL,
    [Description] nvarchar(255) NOT NULL,
    [Code]        nvarchar(20)  NULL,
    [City]        nvarchar(80)  NULL,
    [CountryId]   int NULL REFERENCES [Countries],
    [StateId]     int NULL REFERENCES [States],
    [ManagerId]   uniqueidentifier NULL REFERENCES [Users]  -- informativo: não concede nada
    -- auditoria
);

CREATE TABLE [Teams] (
    [TeamId]      uniqueidentifier NOT NULL PRIMARY KEY,
    [Name]        nvarchar(80)  NOT NULL,
    [Description] nvarchar(255) NOT NULL,
    [UnitId]      uniqueidentifier NOT NULL REFERENCES [BusinessUnits]
    -- auditoria
);
CREATE UNIQUE INDEX [IX_Teams_UnitId_Name] ON [Teams] ([UnitId], [Name]) WHERE [IsDeleted] = 0;

CREATE TABLE [UserRoles] (
    [UserId] uniqueidentifier NOT NULL REFERENCES [Users],
    [RoleId] uniqueidentifier NOT NULL REFERENCES [Roles],
    [CreatedAt] datetime NOT NULL,
    [CreatedById] uniqueidentifier NOT NULL,
    PRIMARY KEY ([UserId], [RoleId])
);

CREATE TABLE [RoleTags] (              -- chips dos perfis
    [RoleTagId] uniqueidentifier NOT NULL PRIMARY KEY,
    [Name]      nvarchar(30) NOT NULL,
    [Color]     nvarchar(20) NOT NULL DEFAULT N'primary'
    -- auditoria
);
CREATE UNIQUE INDEX [IX_RoleTags_Name] ON [RoleTags] ([Name]) WHERE [IsDeleted] = 0;

CREATE TABLE [RoleRoleTags] (
    [RoleId]    uniqueidentifier NOT NULL REFERENCES [Roles],
    [RoleTagId] uniqueidentifier NOT NULL REFERENCES [RoleTags],
    PRIMARY KEY ([RoleId], [RoleTagId])
);

CREATE TABLE [UserTeams] (
    [UserId] uniqueidentifier NOT NULL REFERENCES [Users],
    [TeamId] uniqueidentifier NOT NULL REFERENCES [Teams],
    [CreatedAt] datetime NOT NULL,
    [CreatedById] uniqueidentifier NOT NULL,
    PRIMARY KEY ([UserId], [TeamId])
);

CREATE TABLE [UserUnits] (
    [UserId] uniqueidentifier NOT NULL REFERENCES [Users],
    [UnitId] uniqueidentifier NOT NULL REFERENCES [BusinessUnits],
    [CreatedAt] datetime2 NOT NULL,
    [CreatedById] uniqueidentifier NOT NULL,
    PRIMARY KEY ([UserId], [UnitId])
);
```

---

## 5. 🔐 Autenticação

O servidor guarda a sessão. O navegador recebe apenas um valor aleatório e opaco em um cookie. **Não há JWT nem refresh token, e nenhum valor de autenticação vai no corpo das respostas.**

### 5.1 Senhas

| Regra | Valor |
|---|---|
| Algoritmo | PBKDF2-SHA256, 600.000 iterações, salt de 16 bytes, hash de 32 bytes |
| Formato gravado | `PBKDF2$iterações$salt$hash` (Base64) |
| Comparação | Em tempo constante (`CryptographicOperations.FixedTimeEquals`) |
| Política | 8 a 128 caracteres, com maiúscula, minúscula, número e caractere especial |

### 5.2 Login

```
POST /api/auth/login   { email, password }        cabeçalho X-CSRF-Token
  │
  ├─ usuário não existe?  → verifica um hash falso (mesmo tempo de resposta) → 401
  ├─ conta bloqueada por tentativas?                                        → 401
  ├─ senha errada?        → conta a falha; na 5ª, bloqueia por 15 minutos   → 401
  ├─ conta inativa (bloqueada pelo administrador)?                          → 401
  │
  ├─ zera falhas e bloqueio, grava LastLoginAt
  ├─ revoga a sessão atual (contra fixação de sessão)
  └─ cria sessão nova com token CSRF novo
        │
        ▼
200  Set-Cookie: __Host-session=…
     { csrfToken, expiresAt, user: { id, firstName, lastName, fullName, email, position, mustChangePassword } }
```

Toda recusa devolve a mesma mensagem, **"E-mail ou senha inválidos."**, para não revelar quais e-mails existem.

### 5.3 Recuperação de senha

```
1) POST /api/auth/forgot-password    { email }
      202 sempre, exista ou não o e-mail.
      Se existir e estiver ativo: revoga códigos anteriores, gera 6 dígitos e envia por e-mail.
      No máximo 3 códigos por hora e 10 em 24 horas por conta; acima disso, nada é enviado.

2) POST /api/auth/verify-reset-code  { email, code }
      204 ou 400 "Código inválido ou expirado." Não consome o código.

3) POST /api/auth/reset-password     { email, code, newPassword }
      204. Consome o código, grava a senha e encerra todas as sessões do usuário.
```

- O código vale **15 minutos**, aceita **5 tentativas** e só pode ser usado **uma vez**.
- Só o código mais recente é aceito, e a tentativa é contada antes da conferência: requisições simultâneas não passam de 5. Isso dá no máximo 50 palpites por conta em 24 horas.
- No banco fica `SHA-256("{userId:N}:{código}")`. O Id no hash evita colisão entre usuários.
- Em desenvolvimento sem `Smtp:Host`, o e-mail (com o código) aparece no **console da API**. Fora de desenvolvimento, sem SMTP a API não inicia.

### 5.4 Troca de senha e senha temporária

`POST /api/auth/change-password` exige a senha atual, recusa a repetição dela, encerra todas as sessões e abre uma nova. Erros na senha atual contam para o bloqueio: uma sessão roubada não serve para adivinhar a senha.

Com `MustChangePassword = true`, o usuário só acessa os endpoints de conta. Os controllers protegidos usam a política `PasswordChanged`:

```csharp
.AddPolicy(Policies.PasswordChanged, policy => policy
    .RequireAuthenticatedUser()
    .RequireAssertion(context => !context.User.HasClaim(SessionAuthenticationHandler.IsMustChangePassword)));
```

**Meu perfil.** `GET` e `PUT /api/auth/profile` deixam o próprio usuário alterar nome, sobrenome, celular, cargo, data de nascimento e CPF, sem privilégio em `/users`. A rota não recebe id: vale sempre a sessão. E-mail, senha e perfis não podem ser alterados por ela.

### 5.5 Dois tipos de bloqueio

| Tipo | Campo | Como começa | Como termina |
|---|---|---|---|
| Por tentativas | `LockoutEnd` | 5 senhas erradas | Sozinho em 15 minutos, por redefinição de senha ou pelo desbloqueio |
| Pelo administrador | `IsActive = false` | `POST /api/users/{id}/block` | `POST /api/users/{id}/unblock` |

O bloqueio pelo administrador troca o `SecurityStamp` e revoga os tokens: **as sessões antigas não voltam** depois do desbloqueio. Não é possível bloquear a própria conta nem a do Admin.

### 5.6 Limites por IP

| Política | Endpoints | Padrão | Configuração |
|---|---|---|---|
| `auth` | login, logout, verify-reset-code, change-password | 10 por minuto | `RateLimit:AuthPermitLimit` |
| `csrf` | `GET /api/security/csrf` | 30 por minuto | `RateLimit:CsrfPermitLimit` |
| `password-reset` | forgot-password, reset-password | 5 a cada 15 minutos | `RateLimit:PasswordResetPermitLimit` |

Excedido o limite, a resposta é **429**. Em IPv6, a contagem é pelo prefixo /64. Além do limite por IP, a recuperação de senha tem limite **por conta** ([seção 5.3](#53-recuperação-de-senha)).

---

## 6. 🍪 Sessões

### 6.1 Cookie

```
__Host-session=<256 bits aleatórios em base64url>; HttpOnly; Secure; SameSite=Lax; Path=/
```

O prefixo `__Host-` obriga o navegador a exigir `Secure`, `Path=/` e nenhum `Domain`. Como o cookie é `Secure`, a API precisa de HTTPS.

### 6.2 Prazos

| Sessão | Inatividade | Duração máxima |
|---|---|---|
| Autenticada | 30 minutos (`Session:IdleMinutes`) | 8 horas (`Session:AbsoluteMinutes`) |
| Anônima (antes do login) | 30 minutos | 30 minutos |

### 6.3 Validação a cada requisição

```
cookie → SHA-256 → busca em UserTokens (Type = Session)
   recusa se:  não existe
               revogada ou vencida
               parada há mais que o prazo de inatividade
               usuário excluído ou inativo
               SecurityStamp diferente do usuário (senha trocada ou bloqueio)
   renova LastUsedAt, no máximo uma gravação por minuto
```

A consequência é a **revogação imediata**: excluir, bloquear ou trocar a senha derruba o acesso na requisição seguinte.

Uma sessão anônima não autentica ninguém. Ela existe para dar um token CSRF às telas públicas. As revogadas ou vencidas são apagadas de hora em hora pelo `SessionCleanup`. Tokens de usuários nunca são apagados, só revogados.

### 6.4 Seguro por padrão

Todo endpoint exige autenticação, salvo os marcados com `[AllowAnonymous]`:

```csharp
.SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
```

---

## 7. 🛡️ Proteção CSRF

O `CsrfMiddleware` cobre **todo** POST, PUT, PATCH e DELETE, **sem exceções**, inclusive os anônimos como o login.

```
POST/PUT/PATCH/DELETE
  │
  ├─ origem permitida?  (Origin, ou Referer; conferida com Sec-Fetch-Site)   não → 403 ORIGIN_NOT_ALLOWED
  ├─ há sessão válida?                                                       não → 401 SESSION_EXPIRED
  ├─ veio o cabeçalho X-CSRF-Token?                                          não → 403 CSRF_TOKEN_MISSING
  ├─ é igual ao da sessão?                                                   não → 403 CSRF_TOKEN_INVALID
  └─ segue
```

| `Sec-Fetch-Site` | Aceita quando |
|---|---|
| ausente, `same-origin`, `none` | a origem está em `Cors:AllowedOrigins` ou é a da própria API |
| `same-site` | a origem está em `Cors:AllowedOrigins` |
| `cross-site` ou outro | nunca |

- O token é obtido em `GET /api/security/csrf`, que também é restrito às origens autorizadas e cria a sessão anônima se não houver sessão.
- Login e troca de senha devolvem um token novo.
- **GET nunca altera dados.**
- O frontend precisa estar na **mesma origem** da API (proxy em desenvolvimento) e guarda o token **só em memória**.

---

## 8. ⚙️ Autorização

### 8.1 Direitos efetivos do usuário

```csharp
public record Grant(string ResourceUrl, int SecurityActionId, int ScopeId);

public record UserAccess(Guid UserId, bool IsAdministrator, IReadOnlyList<Grant> Grants)
{
    public int ScopeFor(string resourceUrl, int securityActionId)
    {
        if (IsAdministrator)
            return ScopeIds.Tenant;   // sempre concedido, sem consultar privilégios

        return Grants
            .Where(g => g.SecurityActionId == securityActionId && g.ScopeId is >= ScopeIds.Own and <= ScopeIds.Tenant
                && string.Equals(g.ResourceUrl, resourceUrl, StringComparison.OrdinalIgnoreCase))
            .Select(g => g.ScopeId)
            .DefaultIfEmpty(ScopeIds.None)
            .Max();                   // vale o maior entre os perfis
    }

    public bool Covers(IEnumerable<Grant> grants)
        => IsAdministrator || grants.All(g => g.ScopeId <= ScopeFor(g.ResourceUrl, g.SecurityActionId));
}
```

Um privilégio só conta se **todos** estes itens estiverem válidos:

- o usuário está ativo e não excluído;
- o perfil está ativo e não excluído;
- o privilégio está ativo;
- o recurso está ativo, não excluído e com `IsFeatureEnabled`;
- o módulo do recurso está ativo e não excluído.

### 8.2 Exemplo de cálculo

| Perfil | Recurso | Ação | Escopo |
|---|---|---|---|
| Usuário | `/users` | List | Team |
| Gestor | `/users` | List | Unit |
| Gestor | `/users` | Update | Team |

Um usuário com os dois perfis lista **a unidade** (maior escopo) e altera **a equipe**. Ele não exclui ninguém: não há privilégio de Delete.

### 8.3 Fluxo de cada operação

| Operação | Passos | Fora do alcance |
|---|---|---|
| Listar | exige List → aplica o escopo **no SQL** | os registros não aparecem |
| Consultar | exige Read → confere o alcance | **404** |
| Criar | exige Create → `CheckCreate` | **403** |
| Alterar | exige Update → confere o alcance → `CheckUpdate` | **403** (Administrador: 404) |
| Excluir | exige Delete → confere o alcance → `CheckDelete` | **403** (Administrador: 404) |

Ler um registro fora do alcance é indistinguível de ler um inexistente.

### 8.4 AuthorizationDecorator

Cada entidade informa o recurso e sobrescreve só o que é próprio dela:

```csharp
public abstract class AuthorizationDecorator<TRequest, TResponse, TShort, TKey>
{
    protected abstract string Resource { get; }                          // uma de ResourceKeys

    protected virtual Task<bool> IsInScope(ScopeFilter filter, TKey Id, …) => Task.FromResult(true);
    protected virtual int MinimumScope(int securityActionId) => ScopeIds.Own;

    protected virtual Task CheckCreate(Permission permission, TRequest request, …);
    protected virtual Task CheckUpdate(Permission permission, TKey Id, TRequest request, …);
    protected virtual Task CheckDelete(Permission permission, TKey Id, …);

    public override async Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, …)
    {
        var permission = await Require(currentUserId, SecurityActionIds.List, …);
        return await base.GetAll(query with { Scope = permission.ToFilter() }, currentUserId, …);
    }
}
```

O `ScopeFilter` **nunca vem do cliente**. Uma listagem sem ele lança exceção, o que protege contra uma cadeia montada sem autorização.

Exemplo de uma implementação completa:

```csharp
public class CountriesServiceAuthorization(…) : AuthorizationDecorator<…>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Countries;

    // Catálogo global, sem dono: gravar exige o escopo de todos os registros.
    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Tenant
            : ScopeIds.Own;
}
```

### 8.5 Regras por recurso

| Recurso | Escopo mínimo especial | Regra própria |
|---|---|---|
| `/users` | — | Só o Administrador marca `isAdmin`. Alterar e excluir exigem poder administrar a conta. O e-mail não muda. O histórico (`GET /api/users/{id}/history`) pede Consultar, com a conta ao alcance. |
| `/roles` | — | Só o Administrador marca ou altera perfil de sistema. Alterar e excluir exigem cobrir os direitos do perfil. |
| `/privileges` | — | Criar e alterar: ninguém concede mais do que tem (seção 10). |
| `/units` | Criar: **Tenant** | — |
| `/teams` | Criar: **Unit** | Criar e alterar: a unidade da equipe precisa ser alcançável, o que na prática exige escopo Unit também para alterar. |
| `/user-units` | Gravar: **Unit** | Poder administrar a conta e alcançar a unidade. |
| `/user-teams` | Gravar: **Team** | Poder administrar a conta e alcançar a equipe. |
| `/user-roles` | — | Poder administrar a conta **e** o perfil. |
| `/user-tokens` | — | Revogar exige poder administrar o dono do token. |
| `/modules`, `/resources` | — | Itens do seed: só o Administrador altera. |
| `/scopes`, `/security-actions` | — | Gravar é exclusivo do Administrador. |
| `/countries`, `/states`, `/holidays` | Gravar: **Tenant** | — |
| `/api/role-tags` (usa `/roles`) | Gravar: **Tenant** | Não há recurso próprio: criar, alterar e excluir tag pedem a ação correspondente em `/roles`. |
| `/event-locations`, `/supplier-units` | Gravar: **Team** | A unidade precisa estar ao alcance. |
| `/suppliers`, `/brands`, `/categories` | — | O usuário de fornecedor não cria, altera nem exclui, qualquer que seja o privilégio. |
| `/products` | — | O usuário de fornecedor só cadastra os próprios, e não altera o limite por participante. As listas do formulário (`/api/products/options/*`) pedem só Listar em `/products`. |
| `/orders` | Criar: qualquer (Próprio vale como **Team**) | Não é CRUD: cada operação é autorizada em `OrderService`; aprovar exige a equipe do pedido ou o vínculo com o fornecedor, e ninguém decide o próprio pedido, salvo o Administrador e o perfil Facilities, que decidem as duas etapas e cancelam. A listagem devolve as ações permitidas em cada pedido, só para a tela mostrar os botões. |

### 8.6 Regras de integridade ligadas à segurança

Ficam nos repositórios e valem também para o Administrador:

- O usuário Admin só é alterado por ele mesmo, não perde o perfil e não pode ser excluído ou bloqueado.
- O e-mail de um usuário nunca muda, nem para o Administrador.
- O histórico de alterações só recebe inclusões (contexto do EF e trigger no banco).
- O perfil Administrador não pode ser alterado nem excluído, e o nome é reservado.
- Perfil atribuído a usuários não é excluído; excluir um perfil apaga os privilégios e os vínculos com tags dele.
- Os perfis Facilities e CB Recebimento não são excluídos.
- Excluir um usuário apaga os vínculos, revoga os tokens e o remove como responsável por unidades.
- Recurso de sistema não é excluído e não muda de `Url`.
- Recurso com filhos ou privilégios, e módulo com recursos, não são excluídos.

O Admin e o perfil Administrador são identificados por **Id** (`ProtectedAccounts`), nunca por e-mail ou nome.

---

## 9. 🌍 Alcance dos escopos

`ScopeQueries.cs` é a **única** definição do que cada escopo alcança. A listagem e a verificação por Id usam as mesmas consultas, sempre traduzidas para SQL. Os escopos são **cumulativos**.

### 9.1 Quem são os "membros"

Os escopos partem de um conjunto de usuários:

| Escopo | Membros |
|---|---|
| Own | o próprio usuário |
| Team | + quem está nas **suas equipes** |
| Unit | + quem está nas **suas unidades** e nas equipes dessas unidades |
| Tenant | todos |

### 9.2 Registros comuns (perfis, módulos, recursos, privilégios)

O registro é visível quando **foi criado por um membro**. O alcance é, portanto, de **autoria**.

> ⚠️ Os recursos e perfis do seed foram criados pelo Admin. Um usuário com escopo menor que Tenant só os vê se o Admin estiver entre os seus membros. Para administrar permissões, conceda **Tenant** em `/roles` e `/resources`.

### 9.3 Usuários

Visíveis: os **membros**, mais os usuários **criados por você**.

Os vínculos (`/user-roles`, `/user-teams`, `/user-units`) e os tokens seguem a visibilidade do usuário a que pertencem.

### 9.4 Unidades e equipes

Há duas perguntas diferentes:

- **Alcançável:** posso colocar registros lá? Depende de **vínculo real**.
- **Visível:** posso vê-la? Vínculo **ou** autoria.

| Escopo | Unidades alcançáveis | Equipes alcançáveis |
|---|---|---|
| Own | nenhuma | nenhuma |
| Team | nenhuma | as suas |
| Unit | as suas | as suas e as das suas unidades |
| Tenant | todas | todas |

| Escopo | Unidades visíveis | Equipes visíveis |
|---|---|---|
| Own | criadas por você | criadas por você |
| Team | criadas pelos membros + as das suas equipes | criadas pelos membros + as suas |
| Unit | as anteriores + as suas unidades | as anteriores + as das suas unidades |
| Tenant | todas | todas |

### 9.5 Exemplo

Ana é da unidade **Sul**, equipe **Vendas**. Bruno é da mesma equipe. Carla é da unidade Sul, equipe **Suporte**. Diego é da unidade **Norte**.

| `/users` List de Ana | Ana vê |
|---|---|
| Own | Ana |
| Team | Ana, Bruno |
| Unit | Ana, Bruno, Carla |
| Tenant | Ana, Bruno, Carla, Diego |

(Mais qualquer usuário que Ana tenha cadastrado.)

### 9.6 Coffee Break

O alcance do módulo está em `CoffeeBreakScopes.cs`, não na regra de autoria:

- Marcas, categorias, fornecedores e produtos são catálogos globais para usuários internos.
- Locais de evento e vínculos fornecedor–unidade seguem as unidades do usuário.
- Pedidos seguem a unidade e a equipe do pedido.
- O **usuário de fornecedor** (com vínculo em `Approver`) é externo: só alcança o que é do próprio fornecedor, qualquer que seja o escopo gravado, e só vê pedidos já aprovados na etapa CECO. Não pode ter unidade, equipe nem os perfis Administrador, Usuário, Facilities e CB Recebimento.
- Quem tem a ação Receber enxerga os pedidos aprovados e recebidos de todas as unidades.

A matriz de permissões está no [CoffeeBreak.md](CoffeeBreak.md#53-matriz-de-permissões). Os perfis **Facilities** e **CB Recebimento** vêm no seed, identificados por Id, porque há regras que dependem deles; os de CECO e Fornecedor também vêm no seed, com suas permissões, mas nenhuma regra depende deles e podem ser alterados pelas telas.

---

## 10. 🚫 Regras contra escalada de privilégios

Princípio: **ninguém concede, nem assume uma conta com, mais direitos do que tem.**

### 10.1 Administrar uma conta

```csharp
public async Task EnsureCanManageUser(Permission permission, Guid targetUserId, …)
{
    if (permission.IsAdministrator || targetUserId == permission.Access.UserId)
        return;

    Ensure(await Repository.UserInScope(permission.ToFilter(), targetUserId, …));

    var target = await Repository.GetTargetAccess(targetUserId, …);
    Ensure(target != null && !target.IsAdministrator && permission.Access.Covers(target.Grants));
}
```

Sem isso, bastaria trocar a senha de uma conta mais poderosa para ganhar os direitos dela.

### 10.2 Administrar um perfil

```csharp
public async Task EnsureCanManageRole(Permission permission, Guid roleId, …)
{
    if (permission.IsAdministrator)
        return;

    Ensure(roleId != ProtectedAccounts.AdministratorRoleId);
    Ensure(/* o perfil existe e não está excluído */);
    Ensure(permission.Access.Covers(await Repository.GetRoleGrants(roleId, …)));
}
```

`GetRoleGrants` inclui recursos desativados: reativá-los não pode surpreender quem concedeu o perfil.

### 10.3 Conceder um privilégio

Além de administrar o perfil, o escopo concedido não pode passar do seu:

```csharp
Authorizer.Ensure(url != null
    && request.ScopeId >= ScopeIds.Own
    && request.ScopeId <= permission.Access.ScopeFor(url, request.SecurityActionId));
```

---

## 11. 🧭 Construção dos menus

O menu **não é fixo no frontend**. A API o monta a partir dos módulos, recursos e privilégios.

### 11.1 Endpoint

```
GET /api/security/access
```

```json
{
  "isAdministrator": false,
  "menu": [
    {
      "id": "7a1f0c52-3b9d-4e6a-8c41-524500000001",
      "parentId": null,
      "module": "Administração",
      "resource": "Usuários",
      "url": "/users",
      "icon": "group",
      "moduleIcon": "settings"
    }
  ],
  "permissions": [
    { "resourceId": "7a1f0c52-3b9d-4e6a-8c41-524500000001", "url": "/users", "securityActionId": 1, "scopeId": 2 },
    { "resourceId": "7a1f0c52-3b9d-4e6a-8c41-524500000001", "url": "/users", "securityActionId": 2, "scopeId": 2 }
  ]
}
```

- `menu`: o que aparece na navegação.
- `permissions`: cada ação liberada, com o escopo, para o frontend mostrar ou esconder botões.
- `isSupplier`: indica o usuário de fornecedor, para a tela esconder o que é interno.

### 11.2 Algoritmo

```
1. Calcula os direitos efetivos do usuário (mesma regra da autorização).
2. Busca os recursos ativos: recurso ativo, não excluído, IsFeatureEnabled, módulo ativo.
3. Ordena por: DisplayOrder do módulo, nome do módulo, DisplayOrder do recurso, nome.
4. permissions = para cada recurso × ação, inclui se o escopo for maior que zero.
5. menu        = recursos com IsMenu = true E com permissão de List.
```

```csharp
var menu = resources
    .Where(r => r.IsMenu && access.ScopeFor(r.Url, SecurityActionIds.List) > ScopeIds.None)
    .Select(r => new MenuItem(r.Id, r.ParentId, r.Module, r.Name, r.Url, r.Icon ?? "", r.ModuleIcon ?? ""))
    .ToList();
```

Este endpoint **não usa cache**.

### 11.3 O que decide se um item aparece

| Condição | Se for falsa |
|---|---|
| Recurso ativo e não excluído | some do menu e das permissões |
| `IsFeatureEnabled` | some do menu e das permissões, e os privilégios deixam de valer |
| Módulo ativo e não excluído | todos os recursos dele somem |
| `IsMenu` | some só do menu; a permissão continua |
| Usuário tem **List** | não entra no menu nem abre a rota |

Um módulo sem nenhum item visível não aparece.

### 11.4 Menu do seed

```
Coffee Break (ordem 1)
├── Pedidos           /orders
├── Produtos          /products
├── Fornecedores      /suppliers
├── Locais de evento  /event-locations
├── Marcas            /brands
└── Categorias        /categories
Administração (ordem 2)
├── Usuários      /users
├── Unidades      /units
├── Equipes       /teams
└── Feriados      /holidays
Segurança (ordem 3)
├── Perfis        /roles
├── Permissões    /privileges
├── Módulos       /modules
└── Recursos      /resources
Localidades (ordem 4)
├── Países        /countries
└── Estados       /states
```

"Início" (`/home`) é fixo no frontend e não é um recurso.

Recursos fora do menu (`IsMenu = false`), usados só para autorização:

| Recurso | Pai |
|---|---|
| `/user-roles`, `/user-units`, `/user-teams`, `/user-tokens` | Usuários |
| `/scopes`, `/security-actions` | Permissões |
| `/supplier-units`, `/supplier-users` | — |
| `/tenants` | — |

---

## 12. 💻 Frontend

### 12.1 Peças

| Arquivo (`src/app/`) | Responsabilidade |
|---|---|
| `Services/csrf.ts` | Token CSRF, só em memória |
| `Services/csrf-interceptor.ts` | Envia `X-CSRF-Token` nas chamadas `/api/...` que alteram estado |
| `Services/session-interceptor.ts` | 401 com usuário logado leva ao login |
| `Services/auth.ts` | Login, logout, restauração da sessão, senhas |
| `Services/access.ts` | Menu e permissões |
| `Services/guards.ts` | Proteção das rotas |
| `Pages/authenticated/shell/` | Menu lateral (com tema, **Trocar senha** e **Sair** no rodapé) e ícones; não há barra superior |

### 12.2 Inicialização e interceptors

```typescript
provideHttpClient(withInterceptors([sessionInterceptor, csrfInterceptor])),
provideAppInitializer(() => {
  inject(Csrf).refresh().subscribe({ error: () => {} });
}),
```

Chame a API sempre por **URL relativa** (`/api/...`): o token só é enviado nesses casos. Em desenvolvimento, o `proxy.conf.json` encaminha `/api` para `https://localhost:5001`.

Login, logout e recuperação repetem **uma única vez** quando a resposta é `SESSION_EXPIRED` ou `CSRF_TOKEN_INVALID`, depois de buscar um token novo. A API recusa essas chamadas antes de executá-las, então a repetição é segura.

### 12.3 Guards

| Guard | Rotas | Regra |
|---|---|---|
| `guestGuard` | `/login`, `/remember` | logado vai para `/home` |
| `authGuard` | `/change-password` | exige sessão, aceita senha temporária |
| `internalGuard` | área interna | exige sessão; senha temporária vai para `/change-password` |
| `resourceGuard` | cada tela de recurso | exige List no recurso; senão vai para `/home` |

A verificação de sessão e a de senha temporária ficam na **mesma função**, porque o Angular avalia em paralelo os guards de uma rota.

```typescript
export const resourceGuard: CanActivateFn = (_route, state) => {
  const access = inject(Access);
  const home = inject(Router).createUrlTree(['/home']);
  return access.load().pipe(
    map((data) => access.canOpen(data, state.url) || home),
    catchError(() => of(home)),
  );
};
```

`canOpen` vale para o endereço do recurso e para os subcaminhos dele.

### 12.4 Montagem do menu

O `Shell` agrupa os itens pelo **nome do módulo**, mantendo a ordem da API:

```typescript
protected readonly modules = computed(() => {
  const groups = new Map<string, MenuItem[]>();
  for (const item of this.access.data()?.menu ?? []) {
    groups.set(item.module, [...(groups.get(item.module) ?? []), item]);
  }
  return [...groups].map(([name, items]) => ({ name, items }));
});
```

Cada módulo é um grupo que abre e fecha, um por vez (o da tela atual ou, sem ele, o primeiro). Itens com `parentId` recebem a classe `filho` (recuo). O menu recolhe para só ícones pelo logo.

Os ícones da resposta (`icon` e `moduleIcon`) **não são usados**: o frontend desenha os próprios, em `shell/menu-icon.ts`, escolhidos pela URL do recurso e pelo nome do módulo. Recurso ou módulo sem desenho aparece com um círculo; renomear um módulo exige atualizar o arquivo.

Um recurso do menu sem tela cai na rota `**`, que mostra "Esta tela ainda não foi construída".

### 12.5 Ciclo de vida das permissões

| Momento | O que acontece |
|---|---|
| Primeiro acesso à área interna | `access.load()` busca e guarda em um signal |
| Login, logout, troca de senha | `access.clear()` |
| Salvar permissões, módulos ou recursos | `access.reload()` atualiza o menu na hora |
| Outro usuário muda suas permissões | o menu só muda ao recarregar a página; **a API já recusa** na chamada seguinte |

### 12.6 Botões

Cada tela deriva o que mostrar das permissões:

```typescript
private readonly actions = computed(
  () => new Set(this.access.data()?.permissions
    .filter((p) => p.url === '/states')
    .map((p) => p.securityActionId)),
);
protected readonly canCreate = computed(() => this.actions().has(CREATE));
protected readonly canEdit   = computed(() => this.actions().has(READ) && this.actions().has(UPDATE));
protected readonly canDelete = computed(() => this.actions().has(DELETE));
```

### 12.7 Tela de permissões (`/privileges`)

Uma grade por perfil: recursos nas linhas, ações nas colunas e o escopo em cada célula (—, Próprios, Equipe, Unidade, Todos), com filtro por módulo.

| Mudança na célula | Chamada |
|---|---|
| vazio → escopo | `POST /api/privileges` |
| escopo → outro | `PUT /api/privileges/{id}` (com `version`) |
| escopo → vazio | `DELETE /api/privileges/{id}` |

As chamadas são feitas **uma por vez**; a primeira recusa interrompe as demais, e a tela avisa que parte pode ter sido gravada. O perfil Administrador não aparece na lista. A tela carrega até 100 perfis e 100 recursos.

---

## 13. 📌 Seeds

Os dados iniciais ficam em `Domain/Model/Seed` e são aplicados com `HasData`. Use **GUIDs e datas fixos**; mudar o seed exige migration.

### 13.1 Identificadores fixos

| Item | Id |
|---|---|
| Usuário Admin (`admin@br.zurich.com`) | `DA304DC7-E3FD-49E2-81C6-697A414EDE45` |
| Perfil Administrador | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A01` |
| Perfil Usuário | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A02` |
| Perfil Facilities | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A03` |
| Perfil CB Recebimento | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1A04` |
| Unidade Administrativa | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1B01` |
| Equipe Administrativa | `7A1F0C52-3B9D-4E6A-8C41-2D5E9B7F1C01` |
| Módulo Administração | `7a1f0c52-3b9d-4e6a-8c41-4d4f44550001` |
| Módulo Segurança | `7a1f0c52-3b9d-4e6a-8c41-4d4f44550002` |
| Módulo Localidades | `7a1f0c52-3b9d-4e6a-8c41-4d4f44550004` |
| Módulo Coffee Break | `7a1f0c52-3b9d-4e6a-8c41-4d4f44550005` |

### 13.2 Privilégios do perfil Usuário

O Administrador **não precisa de privilégios**. O perfil Usuário só consulta:

| Recurso | List | Read |
|---|---|---|
| `/users` | Team | Team |
| `/units` | Unit | Unit |
| `/teams` | Team | Team |

### 13.3 Privilégios dos perfis do Coffee Break

| Perfil | Recurso | Ações | Escopo |
|---|---|---|---|
| Facilities | `/orders` | List, Read, Create, Update, Delete, Approve, Receive | Tenant |
| Facilities | `/products`, `/suppliers`, `/event-locations`, `/brands`, `/categories`, `/supplier-units` | List, Read, Create, Update, Delete | Tenant |
| Facilities | `/supplier-users` | List, Read, Create, Delete | Tenant |
| CB Recebimento | `/orders` | List, Read, Receive | Own |

### 13.4 Primeiro acesso

`admin@br.zurich.com` nasce **sem senha**: defina-a pela recuperação de senha (em desenvolvimento, o código aparece no console da API).

---

## 14. 🔌 Referência dos endpoints

### 14.1 Autenticação e acesso

| Método e rota | Acesso | Resposta |
|---|---|---|
| `GET /api/security/csrf` | anônimo | `{ csrfToken }` |
| `POST /api/auth/login` | anônimo | 200 com sessão |
| `POST /api/auth/logout` | anônimo (exige sessão pelo CSRF) | 204 |
| `POST /api/auth/forgot-password` | anônimo | 202 |
| `POST /api/auth/verify-reset-code` | anônimo | 204 |
| `POST /api/auth/reset-password` | anônimo | 204 |
| `POST /api/auth/change-password` | autenticado | 200 com sessão nova |
| `GET /api/auth/me` | autenticado | dados do usuário |
| `GET /api/auth/profile` | autenticado, senha definitiva | dados do próprio usuário |
| `PUT /api/auth/profile` | autenticado, senha definitiva | 204 |
| `GET /api/security/access` | autenticado, senha definitiva | menu e permissões |

### 14.2 Cadastros protegidos

| Rota | Observações |
|---|---|
| `/api/users` | CRUD, mais `POST {id}/block`, `{id}/unblock` e `GET {id}/history` |
| `/api/roles`, `/api/units`, `/api/teams` | CRUD |
| `/api/modules`, `/api/resources`, `/api/privileges` | CRUD |
| `/api/scopes`, `/api/security-actions` | CRUD (gravar só o Administrador) |
| `/api/user-roles`, `/api/user-units`, `/api/user-teams` | chave composta `{userId}/{id}` |
| `/api/user-tokens` | só listar, consultar e revogar |
| `/api/countries`, `/api/states` | CRUD |
| `/api/holidays` | CRUD |
| `/api/role-tags` | CRUD das tags (temas) de perfis (permissões de `/roles`); não concedem acesso |
| `/api/brands`, `/api/categories`, `/api/suppliers`, `/api/products`, `/api/event-locations` | CRUD |
| `/api/supplier-units`, `/api/supplier-users` | listar, consultar, criar e excluir; chave `{supplierId}/{id}` |
| `/api/orders` | pedidos, itens, envio, aprovação, rejeição, cancelamento, clonagem, histórico e listas de seleção |
| `/api/lookups/countries`, `/api/lookups/states` | listas de seleção, para qualquer usuário autenticado |

`/api/user-tokens` não permite criar tokens: isso permitiria entrar como outro usuário.

### 14.3 Erros

As respostas de erro usam `ProblemDetails`. As recusas de segurança trazem também o campo `code`.

| HTTP | Quando |
|---|---|
| 400 | validação ou regra de negócio |
| 401 | sem sessão (`SESSION_EXPIRED`) ou credenciais inválidas |
| 403 | sem permissão, ou recusa de CSRF (`ORIGIN_NOT_ALLOWED`, `CSRF_TOKEN_*`) |
| 404 | inexistente ou fora do alcance |
| 409 | registro alterado por outra pessoa, ou conflito no banco |
| 429 | excesso de tentativas |

Toda alteração devolve o `version` lido: sem ele, 400; desatualizado, 409. Escopos, ações, países e estados não têm versão.

---

## 15. 🛠️ Como proteger uma nova funcionalidade

**Backend**

1. Entidade no Domain (herdando `BaseEntity`) e configuração EF.
2. `DbSet` no `AppDbContext`.
3. DTOs `Request`, `Response` e `Short`.
4. Interface e repositório.
5. Consulta `Visible...` em `ScopeQueries` e método `...InScope` em `IAccessRepository` e `AccessRepository`.
6. `...ServiceAuthorization`, com `Resource` e as regras próprias.
7. Registro com `AddCrud`.
8. Controller herdando `KeyedController` ou `CrudController`.
9. Constante em `ResourceKeys` e um `Resource` com essa `Url` em `Seed/Menus.cs` (GUID fixo). **Sem o recurso, só o Administrador tem acesso.**
10. Migration e testes.

**Frontend**

11. Serviço em `Services/` e tela em `Pages/authenticated/`.
12. Rota antes do `**`, com `canActivate: [resourceGuard]` e `path` igual à `Url` do recurso.
13. Botões conforme as permissões.

**Depois**

14. Conceda os privilégios aos perfis na tela de Permissões.
15. Reinicie a API: a migration grava direto no banco e não limpa o cache em memória.

---

## 16. 🧪 Testes

```shell
dotnet test CoffeeBreak.slnx                                          # todos
dotnet test CoffeeBreak.slnx --filter "FullyQualifiedName~Tests.Unit" # sem banco
```

| Arquivo | O que garante |
|---|---|
| `Unit/AccessRulesTests` | maior escopo entre perfis, `Covers`, Administrador, hash de senha |
| `Unit/SystemCatalogTests` | coerência do seed |
| `Integration/AuthenticationTests` | recuperação de senha, bloqueios, fim das sessões |
| `Integration/PasswordResetLimitTests` | limite de códigos por conta e de tentativas simultâneas |
| `Unit/RateLimitKeyTests` | chave do limite por IP (IPv6 /64) |
| `Integration/SessionTests` | cookie, logout, senha temporária |
| `Integration/CsrfTests` | origem e token |
| `Integration/AuthorizationTests` | negação por padrão, escopo, escalada de privilégios |
| `Integration/CacheTests` | invalidação |
| `Integration/AuditTrailTests` | histórico: registro, transação, concorrência, imutabilidade e permissão |
| `Integration/UserEmailTests` | e-mail único e imutável |
| `Integration/RoleTagTests` | vínculo e filtro por tags, cor, exclusão |
| `Unit/OrderRulesTests` | quantidades, dias úteis e feriados, CNPJ, número do pedido |
| `Integration/CoffeeBreakTests` | fluxo do pedido, alcance do fornecedor, feriados, gestores, recebimento, cancelamento automático e perfis de fábrica |

Os testes de integração sobem a API em memória e criam um banco descartável no LocalDB.

---

## 17. ⚠️ Pontos de atenção

1. **Privilégios de perfis mais fortes.** A exclusão de um privilégio não confere se quem age pode administrar o perfil, e a alteração confere só o perfil **informado**, não o atual. Um não administrador com Delete ou Update em `/privileges` pode retirar ou mover privilégios, dentro do seu alcance, de perfis com mais direitos que os dele.
2. **Senha própria sem a atual.** Quem tem Update em `/users` pode trocar a própria senha por `PUT /api/users/{id}`, sem informar a senha atual.
3. **Dados de teste no seed.** A unidade e a equipe `Teste` são criadas em qualquer ambiente. Nenhuma conta do seed tem senha.
4. **Cache de instância única.** O `DataCache` é em memória: com várias instâncias, seria preciso um cache distribuído. A autorização não é afetada.
5. **Recurso sem funcionalidade.** `/tenants` está no seed sem entidade nem endpoint.
6. **Mensagens em inglês.** O 404 de alteração e exclusão devolve textos como "Unit not found".
7. **Dados pessoais (LGPD).** O perfil `Usuário` consulta, com escopo Equipe, o CPF, o nascimento e o histórico dos colegas. Não há retenção nem criptografia própria desses dados.

---

## 📚 Documentos relacionados

- [ESPECIFICACAO.md](ESPECIFICACAO.md): especificação completa do backend.
- [CoffeeBreak.md](CoffeeBreak.md): regras, permissões e telas do módulo Coffee Break.
- [OWASP.md](OWASP.md): especificação da proteção CSRF e da sessão por cookie.
- [User-Audit-Trail.md](User-Audit-Trail.md): histórico de alterações do usuário.
- [CLAUDE.md](CLAUDE.md): convenções para trabalhar no código.
