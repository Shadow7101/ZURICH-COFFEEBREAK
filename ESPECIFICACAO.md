# CoffeeBreak: especificação do backend

Descreve o que o sistema faz, com detalhe suficiente para reconstruí-lo sem o código. Retrata o comportamento **implementado**; o que parece falha ou pendência está reunido na seção 13. Para trabalhar no código existente, use o [CLAUDE.md](CLAUDE.md).

> **Abrangência.** Este documento cobre a base de usuários, estrutura organizacional e permissões. Ficam fora dele o módulo Localidades, o módulo Coffee Break (que acrescenta as ações 6, Aprovar, e 7, Receber, e os perfis de fábrica Facilities e CB Recebimento) e o cadastro de feriados: veja o [CoffeeBreak.md](CoffeeBreak.md), o [RBAC.md](RBAC.md) e o [CLAUDE.md](CLAUDE.md).

## Sumário

1. [Visão geral](#1-visão-geral)
2. [Solução e dependências](#2-solução-e-dependências)
3. [Modelo de dados](#3-modelo-de-dados)
4. [Dados iniciais (seed)](#4-dados-iniciais-seed)
5. [Convenções da API](#5-convenções-da-api)
6. [Autenticação](#6-autenticação)
7. [Autorização](#7-autorização)
8. [Cadastros](#8-cadastros)
9. [Cache](#9-cache)
10. [Configuração e inicialização](#10-configuração-e-inicialização)
11. [Arquitetura interna](#11-arquitetura-interna)
12. [Critérios de aceite](#12-critérios-de-aceite)
13. [Pendências conhecidas](#13-pendências-conhecidas)

## 1. Visão geral

API REST para gestão de usuários, estrutura organizacional (unidades e equipes) e permissões. Um frontend consome a API e monta o menu a partir dela.

- **Plataforma:** .NET 11, ASP.NET Core, EF Core 11, SQL Server.
- **Autenticação:** sessão no servidor em cookie HttpOnly, com proteção CSRF (seção 6).
- **Autorização:** perfil → privilégio (recurso, ação, escopo).
- **Idioma:** mensagens, comentários e nomes de teste em português; identificadores em inglês.
- **Instalação única:** não há multiempresa. O escopo `Tenant` significa "todos os registros".

## 2. Solução e dependências

`Back/CoffeeBreak.slnx`, todos os projetos em `net11.0`, com `Nullable` e `ImplicitUsings` ligados.

| Projeto | Referencia | Pacotes |
|---|---|---|
| `01-FrontEnd/CoffeeBreak.API` | Application | `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Design`, `Swashbuckle.AspNetCore.SwaggerUI` (11.0.1) |
| `02-Application/CoffeeBreak.Application` | Domain, Persistence | nenhum |
| `03-Domain/CoffeeBreak.Domain` | nenhum | nenhum |
| `04-Data/CoffeeBreak.Persistence` | Domain | `Microsoft.EntityFrameworkCore.SqlServer`, `.Tools` (11.0.1), `Microsoft.Bcl.Cryptography` 11.0.1 (fixado: a versão transitiva tem vulnerabilidade) |
| `05-Tests/CoffeeBreak.Tests` | API | `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.5, `Microsoft.NET.Test.Sdk` 17.14.1, `Microsoft.AspNetCore.Mvc.Testing` 11.0.1, `coverlet.collector` 6.0.4 |

O `UserSecretsId` da API é `coffeebreak-api`.

## 3. Modelo de dados

### 3.1 Campos comuns das entidades auditáveis

`User`, `Role`, `RoleTags`, `Unit`, `Team`, `Module`, `Resource` e `Privilege` herdam `BaseEntity`:

| Campo | Coluna | Observação |
|---|---|---|
| `Id` (Guid) | `<Entidade>Id` (ex.: `UnitId`) | chave primária |
| `CreatedAt` | `datetime`, obrigatório | UTC |
| `CreatedById` | obrigatório | FK para `User`, `Restrict` |
| `UpdatedAt`, `DeletedAt` | `datetime`, nulos | |
| `UpdatedById`, `DeletedById` | nulos | FK para `User`, `Restrict` |
| `IsDeleted` | `bit` | padrão falso no código |
| `IsActive` | `bit` | padrão verdadeiro no código |
| `RowVersion` | `rowversion` | concorrência otimista |

Todas as FKs são `Restrict`, exceto `UserTokens → Users`, que é `Cascade`. A exclusão lógica **não** usa filtro global: cada consulta filtra `IsDeleted`.

### 3.2 Entidades

**User** (tabela `Users`)

| Campo | Regra |
|---|---|
| `FirstName`, `LastName`, `Position` | 80, obrigatórios |
| `Email` | 120, obrigatório; único entre não excluídos (`IX_Users_Email`); **não muda depois do cadastro** |
| `MobilePhone` | 20, nulo |
| `BirthDate` | `date`, nulo |
| `Cpf` | 11, nulo; só os dígitos; sem unicidade |
| `PasswordHash` | 512, obrigatório |
| `MustChangePassword` | padrão falso |
| `FailedLoginAttempts` | padrão 0 |
| `LockoutEnd`, `LastLoginAt` | `datetime`, nulos |
| `SecurityStamp` (Guid) | padrão `NEWID()`; muda quando a senha muda ou a conta é bloqueada |

Não persistidos: `FullName` (nome e sobrenome) e `IsLockedOut(agora)`.

**UserHistory** (`UserHistory`, chave `UserHistoryId`): histórico de alterações do usuário, só inclusão. Não herda `BaseEntity`.

| Campo | Regra |
|---|---|
| `UserId` | usuário alterado; FK `Restrict` |
| `Version` | sequencial por usuário, a partir de 2 (a 1 é o cadastro original) |
| `PreviousData`, `NewData` | JSON com os campos monitorados |
| `ChangedFields` | 500; lista JSON dos campos alterados |
| `ChangedBy` | quem alterou; FK `Restrict` |
| `ChangedAt` | `datetime2`, UTC |

Índice único em (`UserId`, `Version`). O trigger `TR_UserHistory_SomenteLeitura` recusa `UPDATE` e `DELETE`. Detalhes em [User-Audit-Trail.md](User-Audit-Trail.md).

**Catálogos** (`Name` até 80 e `Description` até 255, ambos `NOT NULL`; descrição ausente é gravada como texto vazio)

| Entidade | Tabela | Outros campos | Índice único (entre não excluídos) |
|---|---|---|---|
| `Role` | `Roles` | `IsSystem` | `Name` |
| `Unit` | `BusinessUnits` | | `Name` |
| `Team` | `Teams` | `UnitId` (obrigatório) | `UnitId` + `Name` |
| `Module` | `Modules` | `Icon` (50, `NOT NULL`), `DisplayOrder` | nenhum (unicidade do nome só no código) |

**RoleTags** (`RoleTags`, chave `RoleTagId`): tags de perfil, mostradas na tela como chips.

| Campo | Regra |
|---|---|
| `Name` | 30, obrigatório; único entre não excluídos |
| `Color` | 20, obrigatório; padrão `primary` |

**RoleRoleTags** (`RoleRoleTags`, chave `RoleId` + `RoleTagId`): vínculo entre perfil e tag, sem outros campos; exclusão física. As duas tabelas vêm das migrations `TagsDePerfil` e `CorDasTags`.

**Resource** (`Resources`)

| Campo | Regra |
|---|---|
| `ModuleId` | obrigatório |
| `ParentId` | nulo; autorrelacionamento |
| `Name` | 256, obrigatório |
| `Url` | 256, obrigatório, único entre não excluídos. É a chave usada pela autorização e pelo frontend |
| `Icon` | 256, nulo |
| `DisplayOrder`, `IsMenu`, `IsFeatureEnabled` | obrigatórios |

**Privilege** (`Privileges`): `RoleId`, `ResourceId`, `SecurityActionId`, `ScopeId`. Índice único em (`RoleId`, `ResourceId`, `SecurityActionId`), sem filtro, pois a exclusão é física.

**Scope** e **SecurityAction** (`Scopes`, `SecurityActions`): `Id` inteiro não gerado pelo banco (`ScopeId`, `SecurityActionId`), `Name` (100, obrigatório), `Description` (256, nula). Sem auditoria.

**Vínculos** (chave composta, exclusão física, com `CreatedAt` e `CreatedById`)

| Entidade | Chave | Tipo de `CreatedAt` |
|---|---|---|
| `UserRole` | `UserId` + `RoleId` | `datetime` |
| `UserTeam` | `UserId` + `TeamId` | `datetime` |
| `UserUnit` | `UserId` + `UnitId` | `datetime2` |

**UserToken** (`UserTokens`, chave `UserTokenId`)

| Campo | Regra |
|---|---|
| `UserId` | nulo somente na sessão anônima |
| `Type` | `byte`: 1 `Session`, 2 `PasswordReset` |
| `TokenHash` | `varchar(64)`, SHA-256 em hexadecimal |
| `CsrfToken` | `varchar(64)`, nulo; só nas sessões |
| `SecurityStamp`, `LastUsedAt` | nulos; só nas sessões |
| `CreatedAt`, `ExpiresAt`, `RevokedAt` | `datetime2`; `RevokedAt` nulo |
| `FailedAttempts` | padrão 0 |
| `CreatedByIp` | 45 |

Índices não únicos: `TokenHash` e (`UserId`, `Type`, `RevokedAt`). Um token é ativo quando não foi revogado e não expirou.

Ao configurar o EF, declare os dois lados dos relacionamentos (`User.Roles`, `User.Teams`, `User.Units`, `User.Tokens`, `Role.Privileges`, `Role.RoleTags`, `RoleTags.Roles`, `Module.Resources`, `Team.Users`, `Unit.Users`); do contrário surgem colunas duplicadas `...Id1`.

## 4. Dados iniciais (seed)

Aplicado com `HasData` na migration `Inicial`, com GUIDs e datas fixos (`CreatedAt` 2026-11-22, `CreatedById` = Admin).

### 4.1 Identificadores fixos

| Item | Id |
|---|---|
| Usuário Admin (`admin@br.zurich.com`, "Administrador do Sistema") | `da304dc7-e3fd-49e2-81c6-697a414ede45` |
| Perfil `Administrador` (de sistema, "Acesso total ao sistema.") | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a01` |
| Perfil `Usuário` ("Acesso padrão ao sistema.") | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a02` |
| `Unidade Administrativa` | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1b01` |
| `Equipe Administrativa` (na unidade acima) | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1c01` |

O Admin tem o perfil Administrador e é membro da unidade e da equipe iniciais.

O seed traz ainda a unidade `Teste` (`7af24cb9-25e1-4131-8d89-4184a752e6fd`) e a equipe `Teste` (`ae60951e-d8c1-4192-a9a2-f2e5bc4279b7`), que não são necessárias para recriar o sistema.

**Nenhuma conta tem senha no seed** (`PasswordHash` vazio, que não confere com nenhuma senha): o administrador define a própria pela recuperação. Nunca grave hashes no código. A migration `NeutralizarContasDoSeed` retira, em bancos já existentes, as senhas que vieram de versões anteriores (reconhecidas pelo SHA-256 do hash, sem alterar quem já trocou) e exclui logicamente os dois antigos usuários de exemplo.

### 4.2 Escopos e ações

| Id | Escopo | Descrição | | Id | Ação | Descrição |
|---|---|---|---|---|---|---|
| 1 | Own | Apenas registros criados pelo usuário | | 1 | List | Listar registros |
| 2 | Team | Registros da mesma equipe | | 2 | Read | Consultar um registro |
| 3 | Unit | Registros da mesma unidade | | 3 | Create | Criar registros |
| 4 | Tenant | Todos os registros da empresa | | 4 | Update | Alterar registros |
| | | | | 5 | Delete | Excluir registros |

### 4.3 Módulos

Ids no formato `7a1f0c52-3b9d-4e6a-8c41-4d4f4455000N`.

| N | Nome | Descrição | Ícone | Ordem |
|---|---|---|---|---|
| 1 | Administração | Usuários e estrutura da empresa. | `settings` | 2 |
| 2 | Segurança | Perfis, permissões e menu. | `security` | 3 |
| 3 | Eventos | Cadastro de eventos. | `event` | 1 |

### 4.4 Recursos

Ids no formato `7a1f0c52-3b9d-4e6a-8c41-5245000000NN`. Todos com `IsFeatureEnabled` verdadeiro.

| NN | Nome | Url | Módulo | Pai | Ícone | Ordem | No menu |
|---|---|---|---|---|---|---|---|
| 01 | Usuários | `/users` | 1 | | `group` | 1 | sim |
| 02 | Perfis | `/roles` | 2 | | `admin_panel_settings` | 1 | sim |
| 03 | Unidades | `/units` | 1 | | `domain` | 2 | sim |
| 04 | Equipes | `/teams` | 1 | | `groups` | 3 | sim |
| 05 | Módulos | `/modules` | 2 | | `widgets` | 3 | sim |
| 06 | Recursos | `/resources` | 2 | | `account_tree` | 4 | sim |
| 07 | Permissões | `/privileges` | 2 | | `lock` | 2 | sim |
| 08 | Empresas | `/tenants` | 1 | | `apartment` | 4 | não |
| 09 | Escopos | `/scopes` | 2 | 07 | `target` | 1 | não |
| 10 | Ações | `/security-actions` | 2 | 07 | `bolt` | 2 | não |
| 11 | Perfis do usuário | `/user-roles` | 1 | 01 | `how_to_reg` | 1 | não |
| 12 | Equipes do usuário | `/user-teams` | 1 | 01 | `group_add` | 3 | não |
| 13 | Unidades do usuário | `/user-units` | 1 | 01 | `location_on` | 2 | não |
| 14 | Tokens do usuário | `/user-tokens` | 1 | 01 | `key` | 4 | não |
| 15 | Eventos | `/events` | 3 | | `calendar_month` | 1 | sim |

`/tenants` e `/events` existem só no catálogo, sem endpoint.

### 4.5 Privilégios do perfil `Usuário`

Ids `7a1f0c52-3b9d-4e6a-8c41-5052000000NN`, de 01 a 08.

| Recurso | Ações | Escopo |
|---|---|---|
| `/users` | List, Read | Team |
| `/units` | List, Read | Unit |
| `/teams` | List, Read | Team |
| `/events` | List, Read | Unit |

O perfil Administrador não tem privilégios gravados: o acesso total é implícito.

## 5. Convenções da API

### 5.1 Formato

- JSON em camelCase; enumerações como número; `byte[]` em base64.
- Todo endpoint exige o cookie de sessão, salvo os marcados como anônimos. Todo POST, PUT, PATCH e DELETE exige também a proteção CSRF (seção 6.5).
- Criação: **201** com `{ "id": ... }` (nos vínculos, o id é `{ "userId": ..., "roleId": ... }` etc.). Alteração e exclusão: **204**.

### 5.2 Listagem

| Parâmetro | Regra |
|---|---|
| `page` | 1 a 1.000.000; padrão 1 |
| `pageSize` | 1 a 100; padrão 20 |
| `search` | até 100 caracteres; espaços nas pontas são ignorados |
| `sort` | até 50 caracteres; nome de um campo do item, sem diferenciar maiúsculas |
| `descending` | padrão falso |

Resposta: `{ items, page, pageSize, totalCount, totalPages }`. Um `sort` desconhecido, ou de campo calculado que a consulta não preenche, mantém a ordem padrão. Com `sort`, o desempate é feito pelos campos terminados em `Id`, para a paginação não repetir nem pular registros.

### 5.3 Erros

Sempre `ProblemDetails`, sem detalhes internos.

| Causa | HTTP | Título |
|---|---|---|
| Validação de entrada | 400 | padrão do ASP.NET |
| `BusinessException` | 400 | Regra de negócio violada |
| `UnauthorizedException` | 401 | Não autorizado |
| `ForbiddenException`, `UnauthorizedAccessException` | 403 | Acesso negado |
| `NotFoundException` | 404 | Registro não encontrado |
| `ConcurrencyException`, `DbUpdateConcurrencyException` | 409 | Registro alterado |
| `DbUpdateException` | 409 | Conflito de dados: "Registro duplicado, referência inexistente ou em uso." |
| Limite de tentativas | 429 | |
| Demais | 500 | Erro interno no servidor |

Erros 500 e `DbUpdateException` são registrados em log.

### 5.4 Concorrência

A alteração de uma entidade auditável exige `version`, o valor lido na consulta.

- Sem `version`: 400, "Informe a versão do registro. Recarregue a tela."
- `version` desatualizado: 409, "O registro foi alterado por outra pessoa. Feche, abra novamente e refaça a alteração."

Escopos, ações, vínculos e tokens não têm versão.

## 6. Autenticação

### 6.1 Senhas

- **Política:** 8 a 128 caracteres, com maiúscula, minúscula, número e um caractere que não seja letra nem número. Mensagem: "A senha deve ter entre 8 e 128 caracteres e conter letra maiúscula, letra minúscula, número e caractere especial."
- **Hash:** `PBKDF2$600000$<salt base64>$<hash base64>`, PBKDF2-SHA256, salt de 16 bytes, hash de 32, comparação em tempo constante.

### 6.2 Sessões

O cookie `__Host-session` (HttpOnly, Secure, SameSite=Lax, Path=/, sem Domain) leva 32 bytes aleatórios; o banco guarda só o hash SHA-256. O token CSRF é outro valor de 32 bytes, independente, guardado na sessão.

A cada requisição a sessão é recusada se estiver revogada, parada há 30 minutos, com mais de 8 horas, ou se o usuário não existir, estiver excluído ou inativo, ou tiver outro `SecurityStamp`. `LastUsedAt` é renovado no máximo uma vez por minuto. A sessão anônima vale 30 minutos e, morta, é apagada de hora em hora. Com `MustChangePassword`, a requisição é bloqueada (403) em tudo o que exige a política `PasswordChanged`: os cadastros e `/api/security/access`.

### 6.3 Endpoints

| Rota | Acesso | Entrada | Saída |
|---|---|---|---|
| `GET /api/security/csrf` | anônimo | | `{ csrfToken }`, sem cache; cria a sessão anônima se preciso |
| `POST /api/auth/login` | anônimo | `email` (e-mail, até 120), `password` (até 128) | `AuthResponse` e novo cookie |
| `POST /api/auth/logout` | anônimo | | 204, cookie expirado |
| `POST /api/auth/forgot-password` | anônimo | `email` | 202 com `{ message: "Se o e-mail estiver cadastrado, você receberá um código." }` |
| `POST /api/auth/verify-reset-code` | anônimo | `email`, `code` | 204; não consome o código |
| `POST /api/auth/reset-password` | anônimo | `email`, `code` (6 dígitos), `newPassword` | 204 |
| `POST /api/auth/change-password` | autenticado | `currentPassword`, `newPassword` | `AuthResponse` e novo cookie |
| `GET /api/auth/me` | autenticado | | `AuthUser` |
| `GET /api/auth/profile` | autenticado, senha definitiva | | `ProfileResponse` |
| `PUT /api/auth/profile` | autenticado, senha definitiva | `ProfileRequest` | 204 |

- `AuthResponse`: `csrfToken`, `expiresAt`, `user`.
- `AuthUser`: `id`, `firstName`, `lastName`, `fullName`, `email`, `position`, `mustChangePassword`.

- `ProfileResponse`: `firstName`, `lastName`, `position`, `mobilePhone`, `birthDate`, `cpf`, `version`.
- `ProfileRequest`: os mesmos campos. Nome, sobrenome e cargo obrigatórios (80); os demais opcionais, com as regras da seção 8.1.

**Meu perfil:** altera sempre o usuário da sessão (não há id na rota) e não depende de privilégio em `/users`. E-mail, senha, perfis, unidades e equipes ficam de fora; campos extras no corpo são ignorados. Campo opcional omitido é gravado como vazio. Sem `version`: 400; desatualizado: 409. Alterações em campos monitorados entram no histórico, com o próprio usuário como autor.

**Limite por IP** (janela fixa): `login`, `logout`, `verify-reset-code` e `change-password`, 10 por minuto; `forgot-password` e `reset-password`, 5 a cada 15 minutos; `csrf`, 30 por minuto. Em IPv6, a contagem é pelo prefixo /64.

### 6.4 Regras

**Login** (falhas respondem 401, "E-mail ou senha inválidos."):

1. E-mail inexistente ou excluído: verifica um hash fictício, para o tempo de resposta não denunciar, e recusa.
2. Conta bloqueada por tentativas: recusa.
3. Senha errada: conta a tentativa de forma atômica; na 5ª, bloqueia por 15 minutos e zera o contador. Recusa.
4. Conta inativa: recusa.
5. Sucesso: zera tentativas e bloqueio, grava `LastLoginAt`, revoga a sessão atual e cria outra, com novo token CSRF.

**Logout:** revoga a sessão e expira o cookie.

**Recuperação de senha:**

- Para e-mail inexistente ou conta inativa, nada é enviado e a resposta é a mesma.
- **Limite por conta:** 3 códigos por hora e 10 em 24 horas. Acima disso a resposta continua a mesma, nada é enviado, o último código segue valendo e a API registra um aviso no log.
- Revoga os códigos anteriores e gera um código de 6 dígitos, válido por 15 minutos, gravado como `SHA-256("<userId sem hífens>:<código>")`.
- E-mail, assunto "Código de recuperação de senha":
  ```
  Olá, <primeiro nome>!

  Seu código para redefinir a senha é: <código>
  Ele expira em 15 minutos e só pode ser usado uma vez.

  Se você não pediu a recuperação, ignore este e-mail.
  ```
- Na redefinição, qualquer falha responde 400, "Código inválido ou expirado." O 5º código errado revoga o código. Só o código **mais recente** é aceito. Cada tentativa é reservada antes da conferência (e devolvida no acerto), para requisições simultâneas não passarem de 5.

**Troca de senha:** senha atual errada responde 400, "Senha atual incorreta.", e conta para o bloqueio. A nova deve ser diferente ("A nova senha deve ser diferente da atual."). Revoga todas as sessões e cria uma nova.

**Toda definição de senha** (redefinição ou troca) muda o `SecurityStamp`, limpa `MustChangePassword`, tentativas e bloqueio, e revoga as sessões.

### 6.5 Proteção CSRF

Para POST, PUT, PATCH e DELETE, sem exceções, depois da autenticação e antes da autorização:

1. Origem (`Origin`, ou a origem do `Referer`) igual à da API ou presente em `Cors:AllowedOrigins`; sem as duas, recusa.
2. `Sec-Fetch-Site`: `cross-site` é recusado; `same-site` exige origem da lista.
3. Sessão válida (senão 401 `SESSION_EXPIRED`).
4. Cabeçalho `X-CSRF-Token` igual ao da sessão, comparado em tempo constante.

Recusas 403 trazem `code`: `ORIGIN_NOT_ALLOWED`, `CSRF_TOKEN_MISSING` ou `CSRF_TOKEN_INVALID`. Os logs nunca contêm token ou cookie. `GET /api/security/csrf` também recusa origem externa.

## 7. Autorização

### 7.1 Modelo

Um privilégio concede a um perfil uma ação em um recurso, com um escopo. Cálculo do escopo efetivo para (recurso, ação):

- Perfil Administrador: sempre `Tenant`.
- Demais: o **maior** escopo entre os privilégios dos perfis do usuário, comparando a Url sem diferenciar maiúsculas. Valores fora de 1 a 4 não concedem nada. Sem privilégio, 0.

Só contam perfis não excluídos e ativos, e privilégios não excluídos, ativos, de recurso ativo, habilitado (`IsFeatureEnabled`) e não excluído, em módulo ativo e não excluído.

A autorização é conferida em toda chamada e **nunca** é cacheada.

### 7.2 Alcance dos escopos

Cumulativos. Definidos em um único lugar e usados tanto na listagem quanto na consulta por id.

- **Membros** (conjunto base): o próprio usuário; em Team, também os colegas das suas equipes; em Unit, também os colegas das suas unidades e das equipes delas.
- **Equipes acessíveis:** Team, as suas; Unit, as suas e todas as das suas unidades; Tenant, todas. Own, nenhuma.
- **Unidades acessíveis:** Unit, as suas; Tenant, todas. Own e Team, nenhuma.

| Registro | Visível quando (em Tenant, tudo não excluído) |
|---|---|
| Usuário | é membro, ou foi criado pelo usuário atual |
| Unidade | criada por um membro, ou acessível; em Team ou mais, também a unidade das suas equipes |
| Equipe | criada por um membro, ou acessível |
| Módulo, recurso, privilégio, perfil | criado por um membro |
| Vínculos e tokens | o usuário do vínculo ou token é visível |
| Escopos e ações | sem restrição |

"Acessível" (vínculo real) é diferente de "visível" (inclui autoria): só se coloca um registro em unidade ou equipe **acessível**.

### 7.3 Fluxo de cada operação

| Operação | Ação exigida | Fora do alcance |
|---|---|---|
| Listar | List | o registro não aparece |
| Consultar | Read | 404 |
| Criar | Create | |
| Alterar | Update | 403 (404 para o Administrador) |
| Excluir | Delete | 403 (404 para o Administrador) |

Sem o escopo mínimo, ou com usuário inativo ou excluído: 403, "Você não tem permissão para esta operação."

### 7.4 Regras de proteção

**Administrar uma conta** (dados, senha, vínculos, tokens, bloqueio): permitido ao Administrador e ao próprio usuário. Para terceiros, é preciso que a conta esteja ao alcance, não seja de um Administrador e não tenha, em nenhum (recurso, ação), escopo maior que o de quem age.

**Administrar um perfil** (atribuir, retirar, alterar, conceder): o Administrador pode tudo. Os demais nunca mexem no perfil Administrador, e só administram perfis cujos privilégios estejam todos contidos nos próprios (inclusive os de recursos desativados).

| Cadastro | Escopo mínimo | Regras adicionais (não valem para o Administrador) |
|---|---|---|
| Unidade | Create: Tenant | |
| Equipe | Create: Unit | ao criar e alterar, a unidade informada precisa ser acessível (na prática, alterar também exige Unit) |
| Usuário | | não marca `isAdmin`; alterar e excluir exigem poder administrar a conta |
| Perfil | | não marca `isSystem`; não altera nem exclui perfil de sistema; precisa poder administrar o perfil |
| Privilégio | | ao criar e alterar: poder administrar o perfil informado, e o escopo concedido não pode superar o próprio |
| Usuário–perfil | | poder administrar a conta e o perfil; na alteração, os antigos e os novos |
| Usuário–equipe | Create/Update/Delete: Team | poder administrar a conta e ter a equipe acessível |
| Usuário–unidade | Create/Update/Delete: Unit | poder administrar a conta e ter a unidade acessível |
| Token | | poder administrar a conta dona do token |
| Módulo e recurso | | não altera nem exclui os do seed |
| Escopo e ação | | gravação exclusiva do Administrador |

### 7.5 Menu e permissões

`GET /api/security/access` (exige apenas login, sem privilégio):

```json
{
  "isAdministrator": false,
  "menu": [{ "id", "parentId", "module", "resource", "url", "icon", "moduleIcon" }],
  "permissions": [{ "resourceId", "url", "securityActionId", "scopeId" }]
}
```

- Considera recursos ativos, habilitados e não excluídos, de módulos ativos, ordenados por ordem do módulo, nome do módulo, ordem do recurso e nome.
- `permissions`: uma linha por recurso e ação com escopo maior que 0.
- `menu`: recursos com `IsMenu` que o usuário pode listar; ícones ausentes viram texto vazio.

Serve só para o frontend exibir ou esconder itens.

## 8. Cadastros

Cada cadastro expõe `GET /api/<nome>` (lista), `GET /api/<nome>/{id}`, `POST`, `PUT /{id}` e `DELETE /{id}`, salvo indicação. Os nomes são aparados antes de validar e gravar (exceto nos usuários).

"Auditoria" abaixo significa: `createdAt`, `createdByName`, `updatedAt`, `updatedByName`, `version`. Os itens de lista trazem sempre `createdAt` e `createdByName`, salvo escopos, ações e tokens. `ItemDTO` é `{ id, name }`.

### 8.1 Usuários: `/api/users`

**Entrada:** `firstName`, `lastName`, `position` (obrigatórios, 80), `email` (obrigatório, e-mail, 120), `mobilePhone`, `birthDate`, `cpf` (opcionais), `password` (política de senha), `mustChangePassword`, `isAdmin`, `version`.

- `mobilePhone`: até 20 caracteres, com 8 a 15 dígitos e a pontuação usual. "Informe o celular com DDD."
- `birthDate`: `aaaa-mm-dd`, de 1900-01-01 até hoje. "Informe uma data de nascimento válida."
- `cpf`: com ou sem pontuação, verificadores conferidos, gravado só com os dígitos. "Informe um CPF válido."
- Na alteração, campo opcional omitido é gravado como vazio: envie todos.

**Item:** `id`, `name`, `email`, `position`, `isAdmin`, `isActive`.

**Detalhe:** `id`, `firstName`, `lastName`, `fullName`, `email`, `position`, `mobilePhone`, `birthDate`, `cpf`, `mustChangePassword`, `isAdmin`, `isActive`, `lastLoginAt`, `roles`, `units`, `teams` (listas de `ItemDTO`), auditoria.

**Busca:** nome completo, e-mail, cargo. **Ordem:** nome, sobrenome.

| Regra | Mensagem |
|---|---|
| Senha obrigatória na inclusão | A senha é obrigatória. |
| E-mail único | E-mail já cadastrado. |
| E-mail não muda (só a diferença de maiúsculas é aceita, sem mudar o gravado) | O e-mail não pode ser alterado. |
| O Admin só é alterado por ele mesmo e não deixa de ser administrador | O usuário Admin só pode ser alterado por ele mesmo e não perde o perfil. |
| O Admin não é excluído | O usuário Admin não pode ser excluído. |
| O Admin não é bloqueado | O usuário Admin não pode ser bloqueado. |
| Ninguém bloqueia ou desbloqueia a própria conta | Não é possível bloquear ou desbloquear a própria conta. |

- `isAdmin` não é uma coluna: cria ou remove o vínculo com o perfil Administrador.
- Senha em branco na alteração mantém a atual. Senha nova muda o `SecurityStamp` e revoga todos os tokens do usuário.
- A exclusão é lógica, apaga os vínculos de perfil, equipe e unidade, e revoga os tokens.

**Bloqueio:** `POST /api/users/{id}/block` e `/unblock` (204). Exigem Update em `/users`, alcance e poder administrar a conta. Bloquear põe `IsActive` falso, muda o `SecurityStamp` e revoga os tokens. Desbloquear reativa e limpa o bloqueio por tentativas; o usuário precisa entrar de novo.

**Histórico:** `GET /api/users/{id}/history` (200). Exige Read em `/users` com o usuário ao alcance (fora dele, 404). Devolve, da mais recente para a mais antiga e sem paginação, `version`, `changedAt`, `changedById`, `changedByName`, `previousData`, `newData` e `changedFields`. Campos monitorados: `firstName`, `lastName`, `cpf`, `birthDate`, `mobilePhone`, `position`. O registro acontece no `SaveChanges`, na mesma transação da alteração, e exige `UpdatedById` e `UpdatedAt`.

### 8.2 Perfis: `/api/roles`

**Entrada:** `name` (obrigatório, 3 a 80), `description` (255), `isSystem`, `roleTagIds` (até 20; ausente mantém as tags atuais, lista vazia retira todas), `version`.

**Item:** `id`, `name`, `description`, `tags` (`id`, `name`, `color`), auditoria de criação. **Detalhe:** `id`, `name`, `description`, `isSystem`, `privileges` (`id`, `resourceId`, `securityActionId`, `scopeId`, `version`), auditoria.

**Busca:** nome ou descrição. **Filtro:** `roleTagId`, repetível (perfis com qualquer uma delas). **Ordem:** nome.

**Tags** (`/api/role-tags`, "chips" na tela): `name` (obrigatório, 2 a 30, único entre as não excluídas), `color` (`primary`, `secondary`, `success`, `warning`, `error`, `info`), `version`. São temas para classificar perfis, gravados em `RoleTags` e vinculados em `RoleRoleTags`; não concedem acesso. Usam as permissões do recurso `/roles`, e gravar exige escopo Todos. A exclusão é lógica e retira a tag dos perfis.

| Regra das tags | Resposta |
|---|---|
| Nome único entre as não excluídas | 400, "Já existe um chip com este nome." |
| Cor fora da lista | 400, "Cor inválida." |
| `roleTagIds` com tag inexistente ou excluída | 400, "Chip não encontrado." |
| Alterar ou excluir tag inexistente | 404, "Chip não encontrado." |
| Perfil Administrador | não recebe tags, pois não pode ser alterado |
| Perfil de sistema | só o Administrador vincula ou retira |

| Regra | Mensagem |
|---|---|
| Perfil Administrador é imutável | O perfil Administrador não pode ser alterado ou excluído. |
| Nome `Administrador` é reservado | Nome de perfil reservado. |
| Nome único | Já existe um perfil com este nome. |
| Não excluir perfil em uso | O perfil está atribuído a usuários. |

A exclusão é lógica e apaga fisicamente os privilégios e os vínculos com tags do perfil.

### 8.3 Unidades: `/api/units`

**Entrada:** `name` (obrigatório, 2 a 80), `description` (255), `version`.

**Item:** `id`, `name`. **Detalhe:** `id`, `name`, `description`, `teams` (`ItemDTO`), auditoria.

**Busca:** nome. **Ordem:** nome.

| Regra | Mensagem |
|---|---|
| Nome único | Já existe uma unidade com este nome. |
| Sem equipes para excluir | A unidade possui equipes. Exclua ou mova as equipes antes. |
| Sem usuários para excluir | A unidade possui usuários vinculados. |

### 8.4 Equipes: `/api/teams`

**Entrada:** `name` (obrigatório, 2 a 80), `description` (255), `unitId` (obrigatório), `version`.

**Item:** `id`, `name`, `unitName`. **Detalhe:** `id`, `name`, `description`, `unitId`, `unitName`, auditoria.

**Busca:** nome da equipe ou da unidade. **Ordem:** nome.

| Regra | Mensagem |
|---|---|
| A unidade existe | Unidade inexistente. |
| Nome único na unidade | Já existe uma equipe com este nome na unidade. |
| Sem usuários para excluir | A equipe possui usuários vinculados. |

### 8.5 Módulos: `/api/modules`

**Entrada:** `name` (obrigatório, 2 a 80), `description` (255), `icon` (50), `displayOrder`, `version`.

**Item:** `id`, `name`, `icon`, `displayOrder`. **Detalhe:** mais `description`, `resources` (`ItemDTO`), auditoria.

**Busca:** nome. **Ordem:** ordem de exibição, nome.

| Regra | Mensagem |
|---|---|
| Nome único (o menu agrupa por nome) | Já existe um módulo com esse nome. |
| Sem recursos para excluir | O módulo possui recursos. |

### 8.6 Recursos: `/api/resources`

**Entrada:** `moduleId` (obrigatório), `parentId`, `name` e `url` (obrigatórios, 256), `icon` (256), `displayOrder`, `isMenu`, `isFeatureEnabled`, `version`.

**Item:** `id`, `name`, `url`, `moduleId`, `parentId`, `icon`, `isSystem` (calculado), `moduleName`.

**Detalhe:** mais `moduleName`, `parentName`, `displayOrder`, `isMenu`, `isFeatureEnabled`, auditoria.

**Busca:** nome ou Url. **Ordem:** ordem do módulo, nome do módulo, ordem, nome.

| Regra | Mensagem |
|---|---|
| Url única | Já existe um recurso com esta Url. |
| Url de recurso de sistema é imutável | A Url de um recurso de sistema não pode ser alterada. |
| O módulo existe | Módulo inexistente. |
| Sem ciclos | Um recurso não pode ser pai dele mesmo, nem indiretamente. |
| O pai existe | Recurso pai inexistente. |
| Pai no mesmo módulo | O recurso pai deve ser do mesmo módulo. |
| Não mudar de módulo tendo filhos | O recurso possui filhos: eles ficariam em outro módulo. |
| Recurso de sistema não é excluído | Recurso de sistema não pode ser excluído. |
| Sem filhos para excluir | O recurso possui recursos filhos. |
| Sem privilégios para excluir | Há privilégios para este recurso. |

### 8.7 Privilégios: `/api/privileges`

**Entrada:** `roleId`, `resourceId`, `securityActionId`, `scopeId`, `version`.

**Item:** `id`, `roleId`, `securityActionId`, `scopeId`, `roleName`, `resourceName`, `securityActionName`, `scopeName`. **Detalhe:** mais `resourceId` e auditoria.

**Busca:** nome do perfil ou do recurso. **Ordem:** perfil, recurso, ação.

Valida a existência ("Perfil inexistente.", "Recurso inexistente.", "Ação inexistente.", "Escopo inexistente.") e a unicidade ("Já existe um privilégio para este perfil, recurso e ação."). Exclusão física.

### 8.8 Escopos e ações: `/api/scopes`, `/api/security-actions`

**Entrada:** `name` (obrigatório, 100), `description` (256). **Item e detalhe:** `id`, `name`, `description`. Id inteiro, gerado como o maior existente mais 1.

**Busca:** nome. **Ordem:** id. Os ids do seed (escopos 1 a 4, ações 1 a 5) não são excluídos: "Registro de sistema não pode ser excluído."

### 8.9 Vínculos: `/api/user-roles`, `/api/user-teams`, `/api/user-units`

- Rotas por chave composta: `/{userId}/{roleId}` (ou `teamId`, `unitId`).
- A listagem aceita o filtro `roleId`, `teamId` ou `unitId`.
- **Entrada:** `userId` e o id do alvo. **Item e detalhe:** `userId`, `userName`, id e nome do alvo, `createdAt`, `createdByName`.
- **Busca:** nome do usuário ou do alvo. **Ordem:** primeiro nome, `userId`, id do alvo.
- A alteração troca o vínculo (apaga e cria); se nada mudou, não faz nada.

Mensagens: "Usuário inexistente.", "Perfil inexistente.", "Equipe inexistente.", "Unidade inexistente.", "Associação já cadastrada." O vínculo do Admin com o perfil Administrador não pode ser removido: "O perfil do usuário Admin não pode ser removido."

### 8.10 Tokens: `/api/user-tokens`

Somente `GET` (lista e detalhe) e `DELETE`, que **revoga**, sem apagar. Criar ou alterar tokens pela API permitiria entrar como outro usuário.

**Item:** `id`, `userId`, `userName`, `type`, `createdAt`, `expiresAt`, `revokedAt`. **Detalhe:** mais `failedAttempts`, `createdByIp`. O hash nunca é devolvido.

**Busca:** nome do usuário. **Ordem:** criação, do mais recente.

## 9. Cache

Em memória, válido para uma única instância, com expiração deslizante de 30 minutos.

- Guarda listagens e consultas por id dos cadastros, por usuário.
- A chave de listagem inclui escopo, filtro de vínculo, tags escolhidas, página, tamanho, ordenação e direção. Buscas com `search` não são guardadas.
- Qualquer gravação invalida **tudo**, inclusive o bloqueio de usuários.
- Toda operação de autenticação, mesmo recusada, invalida os dados de usuários e tokens.

## 10. Configuração e inicialização

| Chave | Padrão | Obrigatoriedade |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `Server=localhost;Database=CoffeeBreak;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` | a aplicação não sobe sem ela |
| `Session:IdleMinutes` | 30 | maior que zero |
| `Session:AbsoluteMinutes` | 480 | maior ou igual à inatividade |
| `Smtp:Host`, `Port`, `EnableSsl`, `From`, `UserName`, `Password` | porta 587, SSL ligado, `no-reply@localhost` | fora de Development, `Host` é obrigatório; em Development, sem ele, o e-mail vai para o log |
| `RateLimit:AuthPermitLimit` | 10 por minuto | |
| `RateLimit:PasswordResetPermitLimit` | 5 por 15 minutos | |
| `RateLimit:CsrfPermitLimit` | 30 por minuto | |
| `Cors:AllowedOrigins` | vazio; em Development, `localhost:4200` e `4210`, em HTTP e HTTPS | também vale para o CSRF |

A seção `Session` é validada na inicialização. O CORS libera `GET`, `POST`, `PUT`, `DELETE`, os cabeçalhos `Content-Type` e `X-CSRF-Token`, com credenciais, só para as origens configuradas.

**Ordem do pipeline:** tratamento de exceções → (Development: OpenAPI anônimo em `/openapi/v1.json` e Swagger em `/swagger`; senão: HSTS e HTTPS) → CORS → limite de tentativas → autenticação → CSRF → autorização → controllers.

A política padrão exige usuário autenticado. O documento OpenAPI declara o cookie de sessão nos endpoints não anônimos, e o Swagger UI envia o token CSRF. A aplicação escuta em `https://localhost:5001` e `http://localhost:5000`. As migrations são aplicadas manualmente (`dotnet ef database update`).

## 11. Arquitetura interna

Não há uma classe de serviço por entidade. Cada cadastro é uma cadeia de decorators atrás de `IGenericService<TRequest, TResponse, TShort, TKey>`:

```
Controller → Autorização → Cache → GenericService → Repositório
```

| Peça | Papel |
|---|---|
| `AuthorizationDecorator` | exige o privilégio e confere o alcance; cada entidade informa a Url e sobrescreve `IsInScope`, `MinimumScope`, `CheckCreate`, `CheckUpdate`, `CheckDelete` |
| `CacheDecorator` | lê do `DataCache` e invalida ao gravar |
| `GenericService` | repassa ao repositório |
| Repositório | validação, regras de negócio, exclusão e projeção para DTO |
| `ScopeQueries` | única definição do alcance, sempre traduzida para SQL |
| `Authorizer` | regras comuns de autorização |
| `AuthService` + `AuthServiceCache` | autenticação e invalidação do cache de sessão |
| `KeyedController`, `CrudController` | rotas genéricas |

A listagem recebe o filtro de escopo apenas da autorização; sem filtro, o repositório lança exceção.

## 12. Critérios de aceite

Os testes de integração sobem a API em memória contra um banco temporário (`CoffeeBreakTests_<guid>`, em LocalDB ou no servidor da variável `COFFEEBREAK_TEST_SERVER`), criado pelas migrations e apagado no fim. Há uma trava que impede usar outro banco. O e-mail é substituído por um falso, e os limites de tentativas são elevados.

**Regras puras**

- Sem privilégio não há acesso; vale o maior escopo entre os perfis; escopo fora do catálogo não concede nada.
- O Administrador tem acesso total; um conjunto de direitos só é coberto por escopo igual ou maior.
- A política de senha aceita e rejeita os casos da seção 6.1; o hash usa salt e verifica.
- No seed, ids, urls e nomes não se repetem; recursos apontam para módulo e pai válidos; equipes, para unidades existentes; o perfil `Usuário` só lista e consulta.

**Autenticação e sessões**

- Sem sessão ou com cookie adulterado: 401.
- A recuperação não revela se o e-mail existe.
- O código vale uma vez, e cinco erros o invalidam.
- Login cria sessão e token novos; o logout revoga; a sessão expira por inatividade e pelo prazo máximo.
- Cenários TEST-CSRF-001 a 019 do `OWASP.md`.
- Cinco senhas erradas bloqueiam a conta.
- A conta recebe no máximo 3 códigos de recuperação por hora e 10 por dia; palpites simultâneos não passam de 5; um código anterior não volta a valer.
- Senha temporária só permite trocar a senha; a troca revoga as sessões antigas.
- Usuário excluído perde o acesso na hora.
- Senha trocada pelo administrador encerra as sessões; alterar o cadastro sem trocá-la mantém.

**Dados do usuário e histórico**

- O e-mail não muda pela API nem pelo EF; não há dois usuários não excluídos com o mesmo e-mail.
- Toda mudança em campo monitorado gera uma versão, com antes, depois, autor e horário; sem mudança, não gera.
- Alteração e histórico são gravados juntos ou desfeitos juntos; sem autor, nada é gravado.
- O histórico não pode ser alterado nem excluído, pela aplicação ou pelo banco.
- Ver o histórico exige o mesmo que ver o usuário.

**Bloqueio**

- Bloquear encerra as sessões; desbloquear exige novo login e libera também o bloqueio por tentativas.
- O Admin e a própria conta não são bloqueados.
- Bloquear exige privilégio, alcance e direitos suficientes.

**Autorização**

- Sem privilégio, todos os cadastros respondem 403.
- Cada escopo limita os usuários visíveis: Own, só o próprio; Team, o colega; Unit, a unidade; Tenant, todos.
- A alteração respeita o escopo; revogar um privilégio vale na chamada seguinte.
- Com todas as ações em Team, não é possível tornar-se administrador, conceder o que não tem, entrar em outra unidade ou equipe, executar operação exclusiva do Administrador, nem alterar o Admin.
- Não é possível tomar uma conta com mais direitos.
- O detalhe do perfil devolve as permissões e a versão para alterar o escopo.

**Tags de perfil**

- O perfil recebe e perde tags; sem o campo `roleTagIds`, as atuais são mantidas.
- O filtro por várias tags traz os perfis que têm qualquer uma delas.
- Excluir a tag a retira dos perfis e libera o nome.
- Cor fora da lista é recusada.

**Cache e seed**

- O que um usuário inclui, altera ou exclui aparece para os outros, inclusive em entidades relacionadas.
- Login e logout atualizam tokens e usuários.
- O Admin recebe o menu completo e nasce na unidade e na equipe iniciais.

## 13. Pendências conhecidas

Ao reconstruir, decida se corrige em vez de copiar.

1. **Privilégios de perfis mais fortes:** a exclusão não confere se quem age pode administrar o perfil, e a alteração confere só o perfil **informado**, não o atual. Um não administrador com Delete ou Update em `/privileges` pode retirar ou mover privilégios, dentro do seu alcance, de perfis com mais direitos que os dele.
2. **Dados de teste no seed:** a unidade e a equipe `Teste` são criadas em qualquer ambiente, e a migration `ProdutosDeExemplo` insere dois fornecedores de teste.
3. **Senha própria sem a atual:** quem tem Update em `/users` pode trocar a própria senha por `PUT /api/users/{id}`, sem informar a senha atual.
4. **Mensagens em inglês:** o 404 de alteração e exclusão devolve textos como "Unit not found".
5. **Catálogo sem funcionalidade:** `/events` e `/tenants` aparecem no menu ou nas permissões, sem endpoint.
6. **Dados pessoais (LGPD):** CPF, nascimento e histórico não têm criptografia própria nem prazo de retenção, e o perfil `Usuário` (Read com escopo Team) vê os dos colegas de equipe. Ver a seção 17 do [User-Audit-Trail.md](User-Audit-Trail.md).
7. **E-mail de conta excluída:** o índice único ignora os excluídos, então o e-mail pode ser usado em uma conta nova.
