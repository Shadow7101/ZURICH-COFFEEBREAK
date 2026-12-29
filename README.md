# Zurich Coffee Break

Sistema para pedir coffee break para eventos, com aprovação em duas etapas: primeiro por alguém da equipe (CECO), depois pelo fornecedor.

## Funcionalidades

- **Pedidos:** rascunho, itens com limite por participante, envio, aprovação, rejeição, cancelamento, clonagem e histórico, com avisos por e-mail.
- **Cadastros do Coffee Break:** marcas, categorias, fornecedores, produtos e locais de evento.
- **Administração:** usuários, unidades, equipes e feriados.
- **Segurança:** perfis, permissões por recurso, ação e escopo, módulos e menu dinâmico.
- **Localidades:** países e estados.

## Tecnologias

| Camada | Tecnologia |
|---|---|
| Backend | .NET 11, ASP.NET Core, EF Core |
| Banco | SQL Server |
| Frontend | Angular 22 (standalone, signals, zoneless) |
| Testes | xUnit e Vitest |

A autenticação usa sessão no servidor em cookie `HttpOnly`, com proteção CSRF.

## Estrutura

```text
Back/
  01-FrontEnd/     API (controllers, sessão, CSRF, e-mail)
  02-Application/  autenticação, autorização, cache e serviços
  03-Domain/       entidades, DTOs, regras e seed
  04-Data/         EF Core, repositórios e migrations
  05-Tests/        testes de unidade e de integração
Front/
  zurich-coffee-break/   aplicação Angular
```

## Como executar

### Pré-requisitos

- .NET SDK 11
- Node.js compatível com o Angular 22 e npm
- SQL Server local (e LocalDB, para os testes de integração)
- Ferramenta do EF Core: `dotnet tool install --global dotnet-ef`

### 1. Banco de dados

A conexão padrão é o SQL Server em `localhost`, banco `CoffeeBreak`, com autenticação do Windows. Para mudar, ajuste `ConnectionStrings:DefaultConnection` no `appsettings.json` da API.

```shell
cd Back
dotnet ef database update -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API
```

### 2. API

```shell
cd Back
dotnet dev-certs https --trust
dotnet run --project ./Back/01-FrontEnd/CoffeeBreak.API --launch-profile https
```

A API fica em `https://localhost:5001`, com o Swagger em `/swagger` (só em desenvolvimento).

### 3. Frontend

```shell
cd Front/zurich-coffee-break
npm install
npm start
ng serve
```

Abra `https://localhost:4200`. O certificado é autoassinado, e o navegador pede confirmação no primeiro acesso. As chamadas a `/api` são encaminhadas para a API.

### 4. Primeiro acesso

O administrador é `admin@br.zurich.com`. Para definir a senha, use **recuperar senha** na tela de login. Sem SMTP configurado, o código aparece no console da API.

### 5. Configurar o Coffee Break

1. Crie os perfis (por exemplo, Facilities, CECO e Fornecedor) e suas permissões, conforme a matriz do [CoffeeBreak.md](CoffeeBreak.md).
2. Crie os usuários e vincule perfis, unidades e equipes. O usuário de fornecedor não tem unidade nem equipe: ele é vinculado na tela de Fornecedores.
3. Cadastre marcas, categorias, fornecedores, produtos, locais de evento e feriados.

Para popular um ambiente de desenvolvimento, há o script [seed-exemplo.sql](Back/04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql). Os pré-requisitos estão no cabeçalho dele.

## Testes

```shell
# Backend (a partir de Back/)
dotnet test CoffeeBreak.slnx
dotnet test CoffeeBreak.slnx --filter "FullyQualifiedName~Tests.Unit"   # sem banco

# Frontend (a partir de Front/zurich-coffee-break/)
npm test -- --watch=false
```

Os testes de integração criam um banco temporário no LocalDB e o apagam no final. Para usar outro servidor, defina `COFFEEBREAK_TEST_SERVER`.

## Configuração

| Chave | Uso |
|---|---|
| `ConnectionStrings:DefaultConnection` | Conexão com o banco |
| `Session:IdleMinutes`, `Session:AbsoluteMinutes` | Duração da sessão (padrão: 30 e 480) |
| `Smtp:*` | Envio de e-mails; obrigatório fora de desenvolvimento |
| `Cors:AllowedOrigins` | Origens aceitas, inclusive pela proteção CSRF |
| `CoffeeBreak:AppUrl` | Endereço usado nos links dos e-mails |
| `CoffeeBreak:MinimumBusinessDays` | Antecedência mínima do pedido, em dias úteis (padrão: 3) |
| `CoffeeBreak:TimeZone` | Fuso dos eventos (padrão: `America/Sao_Paulo`) |

## Antes de publicar em produção

- As migrations criam contas e dados de teste (seed). Remova-os ou troque as senhas.
- O cache é em memória: a aplicação supõe uma única instância.
- A lista completa de pendências está no [RBAC.md](RBAC.md).

## Documentação

| Documento | Conteúdo |
|---|---|
| [CoffeeBreak.md](CoffeeBreak.md) | Regras de negócio e telas do módulo Coffee Break |
| [RBAC.md](RBAC.md) | Autenticação, autorização e menus |
| [ESPECIFICACAO.md](ESPECIFICACAO.md) | Especificação da base do backend |
| [OWASP.md](OWASP.md) | Proteção CSRF e sessão por cookie |
| [Step01.md](Step01.md) | Criação do projeto e preparo da máquina |
| [CLAUDE.md](CLAUDE.md) | Convenções para trabalhar no código |
