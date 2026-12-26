# CLAUDE.md

Este arquivo orienta o Claude Code (claude.ai/code) no trabalho com o código deste repositório.

## Visão geral

API REST em .NET 11 / ASP.NET Core, com autenticação JWT e autorização por perfil, recurso, ação e escopo, usando EF Core sobre SQL Server.

- **Idioma:** comentários, mensagens de erro, nomes de testes e commits em português; identificadores de código em inglês.
- **Pastas:** `Back/` contém a solução (`CoffeeBreak.slnx`); `Front/` está vazia; `Step01.md` registra a criação do projeto e o preparo de uma máquina nova.
- **Referência:** o backend foi modelado no projeto irmão `D:\Repositorios\ProEventos\current-version\Back`. Consulte-o para seguir as convenções ao criar funcionalidades. Lá há multiempresa (`Tenant`) e eventos, que **não** existem aqui, e `BusinessUnit`/`BusinessTeam` aqui se chamam `Unit`/`Team`.

## Comandos

Execute a partir de `Back/`.

```shell
# Compilação
dotnet build CoffeeBreak.slnx

# Testes: todos, uma classe, um teste
dotnet test CoffeeBreak.slnx
dotnet test CoffeeBreak.slnx --filter "FullyQualifiedName~AuthorizationTests"
dotnet test CoffeeBreak.slnx --filter "FullyQualifiedName~Logout_revoga_o_refresh_token"

# Apenas os testes de unidade (não precisam de banco)
dotnet test CoffeeBreak.slnx --filter "FullyQualifiedName~Tests.Unit"

# API: https://localhost:5001/swagger (HTTP em http://localhost:5000)
dotnet run --project 01-FrontEnd/CoffeeBreak.API --launch-profile https

# Migrations (requer: dotnet tool install --global dotnet-ef)
dotnet ef migrations add <Nome> -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API
dotnet ef migrations remove -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API
dotnet ef database update -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API

# Certificado HTTPS de desenvolvimento
dotnet dev-certs https --trust

# Segredo do JWT fixo em desenvolvimento
dotnet user-secrets set "Jwt:Key" "<32 caracteres ou mais>" --project 01-FrontEnd/CoffeeBreak.API
```

- Não há linter configurado.
- Uma API em execução (inclusive a iniciada pelo Visual Studio) trava os binários: pare-a antes de compilar, ou use `dotnet test --no-build` se o código não mudou.

## Configuração

| Chave | Uso |
|---|---|
| `ConnectionStrings:DefaultConnection` | Obrigatória. Padrão: `localhost`, banco `CoffeeBreak`, autenticação do Windows. |
| `Jwt:Key` | Segredo HMAC (32+ caracteres). Fora de Development é obrigatório; em Development, sem ele, gera-se um aleatório e os access tokens caem a cada reinício. Nunca versionar. |
| `Jwt:Issuer`, `Jwt:Audience` | Padrão `CoffeeBreak.Api` e `CoffeeBreak.App`. |
| `Jwt:AccessTokenMinutes`, `Jwt:RefreshTokenDays` | Padrão 15 minutos e 7 dias. |
| `Smtp:*` | `Host`, `Port`, `EnableSsl`, `From`, `UserName`, `Password`. Obrigatório fora de Development; em Development, sem `Host`, os e-mails (inclusive o código de recuperação) vão para o log. |
| `RateLimit:AuthPermitLimit` | Login, refresh, logout e troca de senha: 10 por minuto por IP. |
| `RateLimit:PasswordResetPermitLimit` | Recuperação de senha: 5 a cada 15 minutos por IP. |
| `Cors:AllowedOrigins` | Em Development: `http://localhost:4200` e `4210`. |

Swagger e `/openapi/v1.json` só existem em Development. HSTS e redirecionamento para HTTPS só fora dele.

## Arquitetura

### Camadas

| Projeto | Conteúdo |
|---|---|
| `01-FrontEnd/CoffeeBreak.API` | Controllers, JWT, envio de e-mail, tratamento de exceções, `Program.cs`. |
| `02-Application/CoffeeBreak.Application` | Autenticação, autorização, cache e `DependencyInjection.cs`. |
| `03-Domain/CoffeeBreak.Domain` | Entidades (`Model/`, no singular), DTOs, interfaces, exceções, constantes e seed. Não referencia outros projetos. |
| `04-Data/CoffeeBreak.Persistence` | `AppDbContext`, configurações EF, repositórios, migrations, `PasswordHasher`. |
| `05-Tests/CoffeeBreak.Tests` | xUnit: `Unit/` e `Integration/`. |

Dependências: API → Application → (Persistence, Domain); Persistence → Domain. A Application referencia a Persistence diretamente, pois registra o DI e usa o `PasswordHasher`.

Entidades: `Entities/Security` (User, Role, Unit, Team, vínculos e UserToken), `Entities/Menu` (Module, Resource, SecurityAction, Scope, Privilege) e `Entities/Generic` (base).

### A cadeia de CRUD

Não há uma classe de serviço por entidade. O `AddCrud`, em `DependencyInjection.cs`, monta uma cadeia de decorators atrás de `IGenericService<TRequest, TResponse, TShort, TKey>`:

`<Entidade>ServiceAuthorization` → `CacheDecorator` → `GenericService` → repositório

- A classe de autorização informa a URL do recurso (`ResourceKeys`) e sobrescreve só as regras próprias: `IsInScope`, `MinimumScope`, `CheckCreate`, `CheckUpdate`, `CheckDelete`.
- O repositório concentra validação, regras de negócio, exclusão e projeção para DTO.
- O controller herda `KeyedController` (chave simples) ou `CrudController` (chave composta, que declara as próprias rotas).
- DTOs: `TRequest` (entrada), `TResponse` (detalhe), `TShort` (item de listagem).

### Como adicionar uma entidade

1. Entidade no Domain (herdando `BaseEntity`, se for auditável) e configuração EF usando `EntityConfiguration.Configure` ou `ConfigureCatalog` (que exige `Name` até 80 e `Description` até 255, ambos obrigatórios).
2. `DbSet` no `AppDbContext`.
3. DTOs `Request`, `Response` e `Short`.
4. Interface do repositório e implementação.
5. Consulta `Visible...` em `ScopeQueries` e método `...InScope` em `IAccessRepository` e `AccessRepository`.
6. `...ServiceAuthorization`.
7. Registro com `AddCrud` no `DependencyInjection.cs`.
8. Controller.
9. Constante em `ResourceKeys` e um `Resource` com essa URL em `Seed/Menus.cs` (GUID fixo). Sem o recurso, só o Administrador tem acesso.
10. Migration e testes.

## Autorização

Um `Privilege` concede a um `Role` uma `SecurityAction` em um `Resource`, com um `Scope`.

- **Ações:** 1 List, 2 Read, 3 Create, 4 Update, 5 Delete.
- **Escopos**, cumulativos: 1 Own (o que o usuário criou, e ele mesmo), 2 Team, 3 Unit, 4 Tenant. Como não há entidade de empresa, "Tenant" significa todos os registros. `0` é a ausência de acesso.
- Com vários perfis, vale o maior escopo para cada par recurso e ação.
- `Resource.Url` liga privilégios, `ResourceKeys` e o menu do frontend.
- `ScopeQueries.cs` é a única definição do alcance de cada escopo, usada na listagem e na verificação por id. Listagem sem `ScopeFilter` lança exceção.
- O perfil Administrador tem acesso total sem consultar privilégios. Usuário e perfil administradores são protegidos (`ProtectedAccounts`), identificados por Id, nunca por e-mail.
- Ninguém concede, nem assume uma conta com, mais direitos do que tem (`Authorizer`).
- Leitura fora do alcance responde 404; alteração ou exclusão fora do alcance, 403 (404 para o Administrador).
- A autorização nunca é cacheada: revogar um privilégio vale na chamada seguinte.

Escopos mínimos além do padrão:

| Operação | Mínimo |
|---|---|
| Criar unidade | Tenant |
| Criar equipe (e só em unidade ao alcance) | Unit |
| Criar, alterar ou excluir vínculo usuário–equipe | Team |
| Criar, alterar ou excluir vínculo usuário–unidade | Unit |

Exclusivo do Administrador: gravar escopos e ações, marcar perfil como de sistema ou usuário como administrador, e alterar módulos e recursos do seed.

`GET /api/security/access` devolve o menu e as permissões do usuário, apenas para o frontend exibir ou esconder itens. Quem autoriza é sempre a API.

## API

| Rota | Observações |
|---|---|
| `/api/auth` | `login`, `refresh`, `logout`, `forgot-password`, `reset-password`, `change-password`, `me`. |
| `/api/security/access` | Menu e permissões. |
| `/api/users` | CRUD, mais `POST {id}/block` e `{id}/unblock`. |
| `/api/roles`, `/api/units`, `/api/teams` | CRUD. |
| `/api/modules`, `/api/resources`, `/api/privileges`, `/api/scopes`, `/api/security-actions` | CRUD. |
| `/api/user-roles`, `/api/user-units`, `/api/user-teams` | Chave composta `{userId}/{id}`; a listagem filtra por `roleId`, `unitId` ou `teamId`. |
| `/api/user-tokens` | Só listar, consultar e revogar. |

- **Listagem:** `page`, `pageSize` (padrão 20, máximo 100), `search`, `sort` (campo do item; desconhecido mantém a ordem padrão) e `descending`. Resposta: `items`, `page`, `pageSize`, `totalCount`, `totalPages`.
- **Criação:** 201 com `{ "id": ... }`. **Alteração e exclusão:** 204.
- **Erros** em `ProblemDetails` (`GlobalExceptionHandler`); lance a exceção de domínio em vez de montar a resposta:

| Exceção | HTTP |
|---|---|
| `BusinessException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConcurrencyException`, `DbUpdateException` | 409 |

Excesso de tentativas responde 429. Há um exemplo de chamadas em `CoffeeBreak.API.http`.

## Regras de dados

- `BaseEntity` traz auditoria, `IsDeleted`, `IsActive` e `RowVersion`. As datas são gravadas em UTC.
- A alteração precisa devolver o `Version` lido (base64 no JSON): sem ele, 400; desatualizado, 409. Escopos e ações não têm versão.
- A exclusão lógica **não** é um filtro global do EF: cada consulta filtra `IsDeleted`. Índices únicos de nome, URL e e-mail usam `HasFilter("[IsDeleted] = 0")`.
- Vínculos (`UserRole`, `UserTeam`, `UserUnit`) e privilégios são apagados fisicamente. Tokens não são apagados, só revogados.
- Exclusões bloqueadas: módulo com recursos, recurso com filhos ou privilégios, unidade com equipes ou usuários, equipe com usuários, perfil atribuído a usuários e recurso de sistema.
- A chave primária no banco é `<Entidade>Id` (a propriedade continua `Id`). `Unit` usa a tabela `BusinessUnits`.
- Configure os dois lados de cada relacionamento (`WithMany(x => x.Navegacao)`); do contrário o EF cria colunas duplicadas `...Id1`.
- O seed (`Domain/Model/Seed`) é aplicado com `HasData`: mudá-lo exige migration. Use GUIDs e datas fixos. `SystemCatalog` considera de sistema os módulos e recursos do seed.
- O seed ainda contém os recursos `/events` e `/tenants`, sem entidade nem endpoint.

## Autenticação e sessões

- Access token JWT curto, revalidado no banco a cada requisição: usuário excluído, inativo ou com `SecurityStamp` diferente é recusado.
- Refresh token opaco, com rotação, gravado só como hash SHA-256. Reutilizar um já trocado revoga todas as sessões do usuário.
- Senhas em PBKDF2-SHA256. Política: 8 a 128 caracteres com maiúscula, minúscula, número e caractere especial.
- 5 senhas erradas bloqueiam a conta por 15 minutos. O código de recuperação tem 6 dígitos, vale 15 minutos e aceita 5 tentativas.
- Bloqueio pelo administrador (`IsActive = false`) é diferente do bloqueio por tentativas; o desbloqueio libera os dois.
- Todo endpoint exige autenticação, salvo `[AllowAnonymous]`. Os controllers de CRUD exigem ainda que não haja troca de senha pendente (`MustChangePassword`).
- Login inválido e recuperação de senha usam respostas genéricas, para não revelar quais e-mails existem. Mantenha assim.

Primeiro acesso: `admin@br.zurich.com`. Se a senha for desconhecida, use `forgot-password` e `reset-password`.

## Cache

`DataCache` é em memória (vale para uma única instância), com expiração deslizante de 30 minutos. Buscas com `search` não são guardadas.

- Qualquer gravação pela cadeia de CRUD invalida tudo, porque os dados se cruzam.
- Gravações feitas direto no repositório devem passar por `cache.Write` (veja `UserBlockService`).
- A autenticação invalida só os dados de usuários e tokens (`AuthServiceCache`).

## Testes

- Os de integração sobem a API em memória (`ApiFactory`) e criam, pelas migrations, um banco `CoffeeBreakTests_<guid>` em `(localdb)\MSSQLLocalDB`, apagado no final. Outro servidor: variável `COFFEEBREAK_TEST_SERVER`.
- O banco é compartilhado entre os testes da execução: cada teste cria os próprios dados com `Unique(...)` e não presume tabelas vazias.
- Herde de `ApiTest`, que oferece `Admin`, `Anonymous`, `CreateUser`, `CreateUnit`, `CreateTeam`, `CreateRole` e `Grant`.
- `FakeEmailSender` captura os e-mails; os limites de tentativas são elevados nos testes.
