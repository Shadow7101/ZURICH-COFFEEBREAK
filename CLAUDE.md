# CLAUDE.md

Este arquivo orienta o Claude Code (claude.ai/code) no trabalho com o código deste repositório.

## Visão geral

API REST em .NET 11 / ASP.NET Core, com autenticação por sessão em cookie, proteção CSRF e autorização por perfil, recurso, ação e escopo, usando EF Core sobre SQL Server.

- **Idioma:** comentários, mensagens de erro, nomes de testes e commits em português; identificadores de código em inglês.
- **Pastas:** `Back/` contém a solução (`CoffeeBreak.slnx`); `Front/zurich-coffee-break/` é a SPA em Angular 22; `Step01.md` registra a criação do projeto e o preparo de uma máquina nova.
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
```

- Não há linter configurado.
- Uma API em execução (inclusive a iniciada pelo Visual Studio) trava os binários: pare-a antes de compilar, ou use `dotnet test --no-build` se o código não mudou.

## Frontend

Execute a partir de `Front/zurich-coffee-break/`, com a API no ar (perfil `https`).

```shell
ng serve              # https://localhost:4200, com proxy de /api para https://localhost:5001
ng build
ng test --watch=false
```

- O certificado do `ng serve` é autoassinado: o navegador pede confirmação no primeiro acesso.
- Telas em `src/app/Pages` (`no-authenticated` e `authenticated`); serviços, guards e interceptors em `src/app/Services`.
- Chame a API sempre por URL relativa (`/api/...`): o `csrfInterceptor` envia o token só nesses casos.
- Rotas: `guestGuard` (login, remember), `authGuard` (troca de senha) e `internalGuard` (área interna). O Angular avalia em paralelo os guards de uma rota: o que depende da sessão restaurada fica no mesmo guard.
- Os guards só organizam a navegação; quem protege os dados é a API.
- Recurso do menu sem tela cai em `Unavailable`, liberado pelo `resourceGuard` só com a permissão de listar. Ao construir a tela, declare a rota antes do `**`, com o mesmo guard.
- `sessionInterceptor`: um 401 com usuário logado leva ao login.
- Em desenvolvimento sem `Smtp:Host`, o código de recuperação aparece no console da API.
- `/users` (`Pages/authenticated/users`, `Services/users.ts`) é a referência para as próximas telas de CRUD: listagem com busca, ordenação e paginação, formulário e botões conforme as ações permitidas.
- **Cadastro novo e edição abrem em endereço próprio, `/x/new` e `/x/:id`.** Não use modal nem troque o que a tela mostra só por estado interno. Modal fica para confirmações, justificativas e os itens do pedido (`item-dialog.ts`, decisão mantida). Exceção que não deve servir de modelo: os produtos dentro do fornecedor, que não mudam o endereço.
- Para isso, use `Pages/authenticated/record-url.ts`: `/x`, `/x/new` e `/x/:id` numa rota só (`listMatcher`), para a listagem não ser recriada; abra e feche com `recordUrl()`, nunca só trocando o sinal `editing`. Os testes montam a tela pela rota (`RouterTestingHarness`).
- Todo título de tela começa com `<app-page-icon />` (`Pages/authenticated/page-icon.ts`), que mostra o ícone do menu conforme o endereço.
- Todo formulário tem **Voltar** à direita do título (`.titulo` e `.comandos`), onde as listagens têm o botão de novo.
- Toda tela com **Salvar** oferece também **Salvar e fechar**, com `app-split-button` (`Pages/authenticated/split-button`). **Salvar** mantém na tela (o cadastro novo passa a `/x/:id` e o registro é relido, para ter a versão atual); **Salvar e fechar** volta à listagem (nas permissões, ao início). Modais (itens do pedido) e a troca de senha ficam de fora.
- Confirmação de ação concluída (gravar, excluir, aprovar, cancelar, criar) usa o `Snackbar` (`Services/snackbar.ts`, desenhado por `Pages/snackbar`), nunca um parágrafo na tela. Erros continuam na tela, em `.aviso`. Nos testes, confira `TestBed.inject(Snackbar).current()?.text`.
- Toda listagem tem, ao lado do botão de novo (`.comandos`), o botão **Atualizar**, que chama `refresh()` e mantém página, busca e filtros.
- Toda listagem paginada tem, na barra de paginação, o seletor `app-page-size` (`Pages/authenticated/page-size.ts`) com 10, 20 (padrão), 50 e 100 registros; trocar o tamanho volta à primeira página. A escolha fica no `localStorage`, uma por tela (`pageSize:/users`): inicie a consulta com `pageSizeFor(url)` e grave com `rememberPageSize`.
- Data e hora usam `MaskedField` (`Pages/authenticated/orders/masked-field.ts`): o controle recebe e devolve `aaaa-mm-dd` e `hh:mm`, e texto incompleto invalida o formulário. A listagem de pedidos usa o mesmo campo no filtro por período do evento (`eventFrom`, `eventTo`).
- Celular usa `app-phone-field` (`Pages/authenticated/phone-field.ts`, sobre a biblioteca `intl-tel-input`): país com bandeira, código, busca e máscara. O controle recebe e devolve o texto com o código (`+55 11 91234-5678`, até 20 caracteres); sem código, é lido como do Brasil. A API aceita de 8 a 15 dígitos (`UserRequest` e `ProfileRequest`: mude juntos).
- Data de nascimento e CPF do usuário são opcionais. O CPF é gravado só com os dígitos e conferido em `PersonRules` e em `cpf-field.ts` (mude juntos); não há unicidade.
- `/units`, `/modules`, `/resources`, `/roles`, `/teams`, `/countries` e `/states` seguem o mesmo padrão; os estilos de listagem e formulário são compartilhados (`Pages/authenticated/list.css` e `form.css`).
- O visual das tabelas, etiquetas (`.selo`) e iniciais (`.pessoa`, pipe `initials`) está em `src/tabela.css`, global, adaptado do Data Table do PowerApps UI (MIT: mantenha o aviso no topo do arquivo). As ações da linha ficam na **primeira coluna** (à esquerda) e aparecem como ícones: cada botão de `.acoes` precisa de `title`, do texto e de uma classe com ícone (`editar`, `excluir`, `abrir`, `enviar`, `cancelar`, `situacao`). Em tela estreita a listagem vira cartões.
- Habilitar e desabilitar na listagem usa `app-active-toggle` (`Pages/authenticated/active-toggle`), que relê o registro e grava só `isActive`; nos cadastros de tela única, basta `toggleActive` no `catalog-config.ts`. A listagem de perfis não tem o botão, por decisão. Usuários usam o mesmo botão, mas com o bloqueio (`/block` e `/unblock`, com confirmação). Ver [Habilitado e desabilitado](#habilitado-e-desabilitado).
- `/privileges` é uma grade por perfil (recurso × ação, com o escopo na célula), salva privilégio a privilégio.
- O formulário de usuário grava perfis, unidades e equipes depois da conta, um vínculo por vez (`Services/user-links.ts`).
- No campo de preço (`app-decimal-field`, `Pages/authenticated/catalog/decimal-field.ts`), o ponto vira vírgula; o controle entrega número.
- Listagens ordenáveis usam o botão `.ordenar` no cabeçalho, com `aria-sort`; a ordenação é sempre feita pela API (`sort`, `descending`). Referências: `/users` e `/orders`.
- Várias ações secundárias vão no menu `app-menu-button` (`Pages/authenticated/menu-button`), como o **Mais** do pedido.
- `ReasonDialog` pede justificativa obrigatória (10 a 255 caracteres, os mesmos da API, com contador do que falta e depois do que ainda cabe); com `optional`, um texto livre (justificativa na aprovação, observação no recebimento), com o rótulo em `optionalLabel`.
- O menu lateral (`Pages/authenticated/shell`) recolhe para só ícones pelo logo do café; **Tema claro/escuro**, **Trocar senha** e **Sair** ficam no rodapé dele. O tema (`Services/theme.ts`) troca o `color-scheme` e fica no `localStorage`; sem escolha, segue o sistema. A paleta é uma só, em `src/styles.css` (`--cor-*`), com os dois temas em `light-dark()`: use as variáveis em vez de cores soltas. `--cor-borda` separa áreas, `--cor-borda-campo` contorna campos e botões, e cartões têm borda, sem sombra. Não há barra superior. Em tela estreita começa recolhido e, aberto, passa por cima do conteúdo. Cada módulo abre e fecha (um por vez). Os ícones ficam em `shell/menu-icon.ts`, por URL da tela e nome do módulo: ao criar um recurso, acrescente o dele.
- O pedido mostra as etapas do fluxo (`orders/order-steps.ts`). A de um rejeitado ou cancelado sai do histórico: status ou ação nova muda o componente.
- As cores do status do pedido estão em `src/tabela.css` (`.selo.status-N`) e em `OrderPdfDocument`: mude as duas juntas.
- **Chips** são as tags de perfil (ver [Tags de perfil](#tags-de-perfil-chips)). O componente é `app-chip` (`Pages/authenticated/chip`), com `color`, `selectable` (liga e desliga) e `removable` (×). Em `/roles`, `ChipBar` (`Pages/authenticated/roles/chip-bar.ts`) filtra a listagem e, em **Gerenciar chips**, cria, troca a cor e exclui; o formulário do perfil vincula e retira, gravando só ao salvar. Dados em `Services/role-tags.ts`.
- Enquanto a API não responde, use os componentes de `Pages/authenticated/skeleton` (`app-skeleton`, com as propriedades do Skeleton do Mantine, `app-table-skeleton` e `app-form-skeleton`), não o texto "Carregando…". Vale para a primeira carga: ao buscar, ordenar ou paginar, os dados anteriores continuam na tela. Não mostre "Nenhum…" antes da resposta, e tire o skeleton quando houver erro. Botões de envio seguem com "Salvando…".
- Confirmações usam `ConfirmDialog` (`Pages/authenticated/confirm-dialog`), nunca o `confirm()` do navegador.

## Configuração

| Chave | Uso |
|---|---|
| `ConnectionStrings:DefaultConnection` | Obrigatória. Padrão: `localhost`, banco `CoffeeBreak`, autenticação do Windows. |
| `Session:IdleMinutes`, `Session:AbsoluteMinutes` | Padrão 30 e 480 minutos. |
| `Smtp:*` | `Host`, `Port`, `EnableSsl`, `From`, `UserName`, `Password`. Obrigatório fora de Development; em Development, sem `Host`, os e-mails (inclusive o código de recuperação) vão para o log. |
| `RateLimit:AuthPermitLimit` | Login, logout, troca de senha e verificação de código: 10 por minuto por IP. |
| `RateLimit:CsrfPermitLimit` | `GET /api/security/csrf`: 30 por minuto por IP. |
| `RateLimit:PasswordResetPermitLimit` | Recuperação de senha: 5 a cada 15 minutos por IP. |
| `Cors:AllowedOrigins` | Também é a lista de origens aceitas pela proteção CSRF. Em Development: `localhost:4200` e `4210`, em HTTP e HTTPS. |

Swagger e `/openapi/v1.json` só existem em Development. HSTS e redirecionamento para HTTPS só fora dele.

## Arquitetura

### Camadas

| Projeto | Conteúdo |
|---|---|
| `01-FrontEnd/CoffeeBreak.API` | Controllers, sessão e CSRF, envio de e-mail, tratamento de exceções, `Program.cs`. |
| `02-Application/CoffeeBreak.Application` | Autenticação, autorização, cache e `DependencyInjection.cs`. |
| `03-Domain/CoffeeBreak.Domain` | Entidades (`Model/`, no singular), DTOs, interfaces, exceções, constantes e seed. Não referencia outros projetos. |
| `04-Data/CoffeeBreak.Persistence` | `AppDbContext`, configurações EF, repositórios, migrations, `PasswordHasher`. |
| `05-Tests/CoffeeBreak.Tests` | xUnit: `Unit/` e `Integration/`. |

Dependências: API → Application → (Persistence, Domain); Persistence → Domain. A Application referencia a Persistence diretamente, pois registra o DI e usa o `PasswordHasher`.

Entidades: `Entities/Security` (User, Role, Unit, Team, RoleTags, vínculos e UserToken), `Entities/Menu` (Module, Resource, SecurityAction, Scope, Privilege) e `Entities/Generic` (base).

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

- **Ações:** 1 List, 2 Read, 3 Create, 4 Update, 5 Delete, 6 Approve, 7 Receive (as duas últimas só em `/orders`).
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
| Criar, alterar ou excluir tag de perfil | Tenant |

Em pedidos não há mínimo: Criar com escopo Own vale como Team ao escolher unidade e equipe (`OrderService.PlacementFilter`).

Exclusivo do Administrador: gravar escopos e ações, marcar perfil como de sistema ou usuário como administrador, e alterar módulos e recursos do seed.

`GET /api/security/access` devolve o menu e as permissões do usuário, apenas para o frontend exibir ou esconder itens. Quem autoriza é sempre a API.

## Habilitado e desabilitado

`isActive` desabilitado não exclui nada: o que já está vinculado continua. Nas requisições de unidades, equipes, perfis, módulos, recursos, países e estados ele é opcional (ausente mantém a situação).

- Unidades e equipes: não entram em pedido novo nem em troca (a API recusa). Países e estados: só deixam de ser oferecidos (o estado segue o país). Nenhum deles muda escopos ou o que se enxerga.
- Perfis, módulos e recursos desabilitados deixam de conceder acesso. Perfis de sistema e os cadastros de módulos e recursos não podem ser desabilitados.
- Marcas e categorias não entram em produto novo; locais e produtos, em pedido; feriados deixam de contar.
- Nas seleções do frontend, desabilitado não aparece, salvo se já for o valor escolhido (`isActive !== false || id === atual`).

## Tags de perfil (chips)

Temas livres para classificar perfis (`RoleTags`), ligados a eles por `RoleRoleTags`. Não têm relação com módulos e **não concedem acesso**.

- Campos: `Name` (2 a 30, único entre as não excluídas) e `Color` (`primary`, `secondary`, `success`, `warning`, `error`, `info`; padrão `primary`). A lista de cores está no `RoleTagRequest`, em `TAG_COLORS` e no `chip.css`: mude as três juntas.
- A cadeia de CRUD usa o recurso `/roles` (`RoleTagsServiceAuthorization`): não há recurso nem privilégio próprio. Gravar tag exige Tenant.
- O vínculo vai no `roleTagIds` do perfil (até 20): ausente mantém, lista vazia retira todas. Por isso valem as regras de alterar o perfil: o Administrador não recebe tags, e perfil de sistema só o Administrador altera.
- Excluir a tag é exclusão lógica e apaga os vínculos; excluir o perfil também apaga os vínculos.
- A listagem de perfis aceita `?roleTagId=` repetido e traz quem tem **qualquer uma** delas. O filtro entra na chave do cache (`CacheDecorator`).
- Não há tags no seed.

## Módulo Coffee Break

A especificação está em `CoffeeBreak.md`. Entidades em `Model/Entities/CoffeeBreak`; o restante usa a pasta `Orders` em cada camada.

- **Namespace:** `...Entities.CoffeeBreak` esconde o namespace raiz: dentro de `CoffeeBreak.Domain.*`, um nome completo `CoffeeBreak.X` precisa de `global::`.
- Os cadastros usam a cadeia de CRUD, com alcance em `CoffeeBreakScopes.cs` (catálogos globais, **não** `CreatedInScope`).
- Pedidos não são CRUD: `OrderService` autoriza cada operação e `OrderRepository` concentra as regras. Não há exclusão, só cancelamento.
- Fluxo: rascunho → CECO → fornecedor → aprovado → recebido. Finais: recebido, rejeitado e cancelado. O Administrador e o perfil Facilities administram o módulo: decidem as duas etapas (até no próprio pedido) e cancelam até antes do recebimento.
- `Facilities` e `CB Recebimento` são perfis do seed, identificados por Id (`ProtectedAccounts`), não são excluídos nem dados a usuário de fornecedor (`InternalRoleIds`).
- `CECO` e `Fornecedor` também vêm no seed, com privilégios, mas são perfis comuns: nenhuma regra depende deles.
- "Gestor" (`OrderService.IsManager`) é o Administrador ou o Facilities. Ele não conta como aprovador possível na submissão.
- Receber é uma ação própria (7): quem a tem enxerga os aprovados e recebidos de todas as unidades (`VisibleOrders`).
- Prazos: CECO até 24 horas antes (`OrderRules.CecoDeadline`); fornecedor até o início do evento (salvo gestor); recebimento a partir do dia do evento.
- A tela mostra botões só conforme `allowedActions`; regra nova de quem pode agir muda `AllowedActions`, `FillListActions` (ações da listagem) e a verificação da operação juntas.
- Pedido sem aprovação CECO a menos de 24 horas do evento é cancelado por `ExpiredOrdersCancellation`; no histórico, autor nulo aparece como "Sistema".
- O usuário de fornecedor não grava fornecedor (nem o próprio), marcas nem categorias, qualquer que seja o privilégio (`InternalOnly` na API, `internalOnly` no `catalog-config.ts`): é atribuição do Facilities.
- Usuário de fornecedor (com vínculo em `Approver`) é externo: só alcança o próprio fornecedor e não pode ter unidade, equipe nem os perfis Administrador e Usuário.
- Configuração: `CoffeeBreak:AppUrl` (links dos e-mails), `CoffeeBreak:MinimumBusinessDays` (3) e `CoffeeBreak:TimeZone` (`America/Sao_Paulo`).
- Frontend: os cinco cadastros são uma tela só (`Pages/authenticated/catalog`, configurada em `catalog-config.ts`, que serve também aos feriados); pedidos em `Pages/authenticated/orders`, com itens incluídos e alterados em `item-dialog.ts`.
- A imagem do produto fica em `ProductImages` (1:1), fora da cadeia de CRUD (`ProductImageService`): só JPEG, PNG ou WebP, conferidos pelo conteúdo (`ImageRules`), até 2 MB. `imageVersion` no produto indica que há imagem e vai na URL (`?v=`). No frontend, `catalog/product-image.ts` (reduz a 800 px antes de enviar) e o modal do item.
- Exportação e importação de produtos em CSV (`ProductImportService`, `ProductSheet`, tela `/products/import`): a chave de sincronização é o `ProductId` e a coluna `Versão` impede sobrescrever alteração posterior; o `ProductImport` é a chave de idempotência e o histórico. Nunca exclui. Campo novo no produto: avalie se entra no CSV (`ProductSheet`: colunas, exportação, análise e comparação) e em `ProductImportService.Apply`. Especificação em `product-Idempotency-key.md`.
- Dumps do banco nunca vão para o Git (o `.gitignore` recusa os `.sql` de `Scripts/` que não sejam `seed-*`).
- Dados de exemplo: `04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql` (só desenvolvimento, só em tabelas vazias; fora das migrations).
- Imagens de exemplo: `Scripts/seed-imagens.sql` (só desenvolvimento, liga por CNPJ e nome do produto, não troca imagem existente); autores e licenças em `seed-imagens-creditos.md`.
- A migration `ProdutosDeExemplo` insere, em qualquer ambiente, os dois fornecedores de teste (ligados à unidade do seed), com 28 produtos cada, e as marcas e categorias usadas. Só grava o que não existe e não usa `HasData`.

## Histórico de alterações (auditoria)

- `AppDbContext.SaveChangesAsync` grava o histórico junto com a alteração (`Persistence/Auditing`), na mesma transação. Hoje monitora usuários (`UserHistory`): nome, sobrenome, CPF, nascimento, celular e cargo.
- **Alteração de campo monitorado precisa definir `UpdatedById` e `UpdatedAt`**; sem eles, a gravação é recusada. Não use `ExecuteUpdate` nem SQL direto nesses campos: não passam pelo histórico (há um teste para o `ExecuteUpdate`).
- Somente inclusão: o contexto recusa alterar ou excluir, e o trigger `TR_UserHistory_SomenteLeitura` também. Migration que recrie a tabela precisa recriar o trigger.
- Campo novo: acrescente em `AuditRules` e o rótulo em `user-history.ts`. Tabela nova: subclasse de `ChangeHistory`, configuração (`ChangeHistoryConfiguration`), regra, migration com o trigger e a consulta.
- `GET /api/users/{id}/history` exige o mesmo que consultar o usuário; a tela é a aba "Histórico de Alterações" do cadastro.
- Especificação, adaptações e pendências de LGPD em `User-Audit-Trail.md`.

O e-mail do usuário **nunca muda** depois do cadastro: o `UserRepository` responde 400 e o EF recusa a alteração (`SetAfterSaveBehavior`). É único entre os usuários não excluídos (`IX_Users_Email`).

## Feriados

Recurso `/holidays` do módulo Administração (`Entities/Calendar`, pasta `Calendar` em cada camada). Os feriados ativos não contam como dia útil em `OrderRules.EarliestEventDate`; valem para todas as unidades e não se repetem de um ano para outro.

## API

| Rota | Observações |
|---|---|
| `/api/auth` | `login`, `logout`, `forgot-password`, `verify-reset-code`, `reset-password`, `change-password`, `me`. `GET`/`PUT profile`: o próprio usuário altera nome, sobrenome, celular, cargo, data de nascimento e CPF (tela `/profile`, aberta pelo nome no menu), sem privilégio em `/users`. |
| `/api/security/csrf` | Token CSRF; sem sessão, cria uma anônima. |
| `/api/security/access` | Menu e permissões. |
| `/api/users` | CRUD, mais `POST {id}/block` e `{id}/unblock`. |
| `/api/roles`, `/api/units`, `/api/teams` | CRUD. A listagem de perfis aceita `roleTagId` repetido. |
| `/api/role-tags` | CRUD das tags de perfil (chips), com as permissões de `/roles`. |
| `/api/countries`, `/api/states` | CRUD, chave inteira informada no cadastro (ISO e IBGE); gravar exige escopo Tenant. A listagem de estados aceita `countryId`, e a de recursos, `moduleId`. |
| `/api/orders` | Não é CRUD. A listagem traz `version`, `requestedAt` e `allowedActions` (`edit`, `submit`, `cancel`) por item. Rotas: `submit`, `approve`, `reject`, `receive`, `cancel`, `clone`, `items`, `history` e `options/*`. `GET {id}/pdf` baixa o pedido fora do rascunho, com o histórico de aprovação em outra página (`OrderPdfDocument`; os nomes das ações e dos status repetem os de `orders.ts`; PDFsharp/MigraDoc; usa a Consolas do Windows). |
| `/api/products/options/*` | `suppliers`, `brands` e `categories` para a tela de produtos, só com Listar em `/products`, sem exigir privilégio nos cadastros. O usuário de fornecedor recebe só o próprio. A tela usa estas rotas, não `/api/suppliers`, `/api/brands` e `/api/categories`. |
| `/api/products/{id}/image` | Imagem única do produto: GET (Consultar), PUT multipart `file` e DELETE (Alterar), com o produto ao alcance. No pedido, `GET /api/orders/options/products/{id}/image`. |
| `/api/products/export`, `/api/products/imports` | CSV por fornecedor: exportar (`?supplierId=`), prévia (multipart `supplierId` e `file`), `{id}/confirm`, histórico e `{id}/report`. Permissões de `/products`, com o fornecedor ao alcance. |
| `/api/holidays` | CRUD dos feriados (módulo Administração), desconsiderados na antecedência dos pedidos; gravar exige escopo Tenant. |
| `/api/lookups/countries`, `/api/lookups/states` | Listas completas para seleção, para qualquer usuário autenticado; `states` aceita `countryId`. |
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
- Vínculos (`UserRole`, `UserTeam`, `UserUnit`, `RoleRoleTags`) e privilégios são apagados fisicamente. Tokens não são apagados, só revogados (exceto as sessões anônimas).
- Os itens do pedido (`OrderItem`) têm a auditoria do `BaseEntity`, mas também são apagados fisicamente: `IsDeleted` e `DeletedAt` não são usados.
- Exclusões bloqueadas: módulo com recursos, recurso com filhos ou privilégios, unidade com equipes ou usuários, equipe com usuários, perfil atribuído a usuários e recurso de sistema.
- A chave primária no banco é `<Entidade>Id` (a propriedade continua `Id`). `Unit` usa a tabela `BusinessUnits`.
- Configure os dois lados de cada relacionamento (`WithMany(x => x.Navegacao)`); do contrário o EF cria colunas duplicadas `...Id1`.
- O seed (`Domain/Model/Seed`) é aplicado com `HasData`: mudá-lo exige migration. Use GUIDs e datas fixos. `SystemCatalog` considera de sistema os módulos e recursos do seed.
- Países e estados (`Entities/Location`) são catálogos fixos do seed, com chave inteira (ISO e IBGE). A unidade usa `CountryId` e `StateId`; o país é preenchido pelo estado.
- O seed ainda contém o recurso `/tenants` (fora do menu), sem entidade nem endpoint.

## Autenticação e sessões

- Sessão no servidor (`UserTokens`, tipo `Session`), identificada pelo cookie `__Host-session` (HttpOnly, Secure, SameSite=Lax). No banco fica só o hash SHA-256. **Nenhum token de autenticação vai no corpo de respostas.**
- A sessão é conferida no banco a cada requisição: revogada, parada há mais de 30 minutos, com mais de 8 horas, ou de usuário excluído, inativo ou com `SecurityStamp` diferente, é recusada.
- Login e troca de senha criam sessão e token CSRF novos.
- O cookie `Secure` exige HTTPS: use o perfil `https`.

## CSRF

- O `CsrfMiddleware` cobre todo POST, PUT, PATCH e DELETE, **sem exceções**, inclusive os anônimos: origem (ou Referer), `Sec-Fetch-Site` e cabeçalho `X-CSRF-Token` igual ao da sessão.
- Recusas em `ProblemDetails` com o campo `code`: `ORIGIN_NOT_ALLOWED` e `CSRF_TOKEN_MISSING`/`CSRF_TOKEN_INVALID` (403), `SESSION_EXPIRED` (401).
- GET nunca altera dados.
- O frontend deve ficar na mesma origem da API (proxy em desenvolvimento) e guardar o token CSRF só em memória.
- A especificação está em `OWASP.md`.

- Senhas em PBKDF2-SHA256. Política: 8 a 128 caracteres com maiúscula, minúscula, número e caractere especial.
- 5 senhas erradas bloqueiam a conta por 15 minutos. O código de recuperação tem 6 dígitos, vale 15 minutos e aceita 5 tentativas; a conta recebe no máximo 3 por hora e 10 por dia, e só o último vale (`AuthService`). Os limites por IP contam IPv6 pelo /64.
- Bloqueio pelo administrador (`IsActive = false`) é diferente do bloqueio por tentativas; o desbloqueio libera os dois.
- Sessões anônimas revogadas ou vencidas são apagadas de hora em hora (`SessionCleanup`).
- Todo endpoint exige autenticação, salvo `[AllowAnonymous]`. Os controllers de CRUD exigem ainda que não haja troca de senha pendente (`MustChangePassword`).
- Login inválido e recuperação de senha usam respostas genéricas, para não revelar quais e-mails existem. Mantenha assim.

Primeiro acesso: `admin@br.zurich.com`, que nasce sem senha (defina com `forgot-password` e `reset-password`). Nenhuma conta do seed tem senha: não grave hashes no código.

## Cache

`DataCache` é em memória (vale para uma única instância), com expiração deslizante de 30 minutos. Buscas com `search` não são guardadas.

- Qualquer gravação pela cadeia de CRUD invalida tudo, porque os dados se cruzam.
- Gravações feitas direto no repositório devem passar por `cache.Write` (veja `UserBlockService`).
- A autenticação invalida só os dados de usuários e tokens (`AuthServiceCache`).

## Testes

- Os de integração sobem a API em memória (`ApiFactory`) e criam, pelas migrations, um banco `CoffeeBreakTests_<guid>` em `(localdb)\MSSQLLocalDB`, apagado no final. Outro servidor: variável `COFFEEBREAK_TEST_SERVER`.
- O banco é compartilhado entre os testes da execução: cada teste cria os próprios dados com `Unique(...)` e não presume tabelas vazias.
- Herde de `ApiTest`, que oferece `Admin`, `Anonymous`, `CreateUser`, `CreateUnit`, `CreateTeam`, `CreateRole` e `Grant`.
- `ApiClient` age como o navegador (cookie, origem e token CSRF); `SignIn` abre outra sessão. `FakeEmailSender` captura os e-mails; os limites de tentativas são elevados nos testes.
