# Zurich Coffee Break

Sistema para pedir coffee break para eventos, com aprovação em duas etapas, primeiro por alguém da equipe (CECO) e depois pelo fornecedor, e confirmação do recebimento na entrega.

## Funcionalidades

- **Pedidos:** rascunho, itens com limite por participante, envio, aprovação, rejeição, recebimento, cancelamento, clonagem e histórico, com busca, ordenação, status coloridos e avisos por e-mail. A rejeição e o cancelamento exigem justificativa; na aprovação ela é opcional.
- **Produtos em massa:** exportação e importação por fornecedor em CSV, com prévia, confirmação, histórico e relatório por linha; reimportar o mesmo arquivo não duplica nada ([detalhes](product-Idempotency-key.md)).
- **Listagem de pedidos:** mostra quem criou e quando (a criação no rascunho, o envio depois) e permite editar, enviar para aprovação e cancelar na própria linha, conforme o status e a permissão.
- **Etapas do pedido:** a tela mostra o caminho Rascunho, CECO, Fornecedor, Aprovado e Recebido, com a etapa atual ou onde o pedido foi rejeitado ou cancelado.
- **PDF do pedido:** disponível depois do rascunho, pelo botão **Baixar PDF**, com o histórico de aprovação em página própria.
- **Prazos:** 3 dias úteis de antecedência; sem aprovação CECO a menos de 24 horas do evento, o sistema cancela o pedido.
- **Cadastros do Coffee Break:** marcas, categorias, fornecedores, produtos (com imagem) e locais de evento.
- **Administração:** usuários, unidades, equipes e feriados. O e-mail do usuário não pode ser alterado depois do cadastro.
- **Dados pessoais:** celular com país e máscara, cargo, data de nascimento e CPF (os dois últimos opcionais).
- **Meu perfil:** clicando no próprio nome, no rodapé do menu, o usuário altera os seus dados sem precisar de permissão em Usuários.
- **Histórico de alterações:** cada mudança de nome, sobrenome, CPF, nascimento, celular ou cargo guarda o antes, o depois, quem e quando. Na edição do usuário, a aba **Histórico de Alterações** compara versões. Detalhes no [User-Audit-Trail.md](User-Audit-Trail.md).
- **Segurança:** perfis, permissões por recurso, ação e escopo, módulos e menu dinâmico.
- **Chips de perfil:** temas coloridos para organizar e filtrar os perfis, criados na própria tela. Não concedem acesso.
- **Localidades:** países e estados.
- **Navegação:** menu lateral com ícones e módulos que abrem um por vez; recolhe para só ícones pelo logo. O tema claro/escuro, **Trocar senha** e **Sair** ficam no rodapé do menu, e não há barra superior. Em tela estreita começa recolhido.
- **Listagens:** ações em ícones na primeira coluna, etiquetas de situação e, em tela estreita, cartões.

## Fluxo do pedido

```mermaid
stateDiagram-v2
    [*] --> Rascunho
    Rascunho --> AguardandoCECO : enviar
    AguardandoCECO --> AguardandoFornecedor : aprovar
    AguardandoFornecedor --> Aprovado : aprovar
    Aprovado --> Recebido : confirmar recebimento
    AguardandoCECO --> Rejeitado : rejeitar
    AguardandoFornecedor --> Rejeitado : rejeitar
    Rascunho --> Cancelado : cancelar
    AguardandoCECO --> Cancelado : cancelar ou prazo vencido
    AguardandoFornecedor --> Cancelado : cancelar
    Aprovado --> Cancelado : cancelar
```

| Perfil | O que faz | Origem |
|---|---|---|
| Facilities | Cadastros e pedidos; decide as duas etapas e cancela até antes do recebimento | De fábrica |
| CB Recebimento | Confirma a entrega, em qualquer unidade | De fábrica |
| Aprovador CECO | Aprova os pedidos das suas equipes | Vem no seed |
| Fornecedor | Mantém seus produtos e aprova os próprios pedidos; não altera o próprio cadastro, marcas nem categorias | Vem no seed |
| Administrador | Acesso total | De fábrica |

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

Rode o mesmo comando depois de atualizar o código, sempre que houver migration nova, e antes de subir a API nova (a `HistoricoDoUsuario`, por exemplo, cria a tabela sem a qual os dados do usuário não são alterados). A migration `FluxoRecebimento` tem cuidados próprios: veja a [implantação da versão 6.0](CoffeeBreak.md#23-implantação-da-versão-60).

### 2. API

```shell
cd Back
dotnet dev-certs https --trust
dotnet run --project 01-FrontEnd/CoffeeBreak.API --launch-profile https
```

A API fica em `https://localhost:5001`, com o Swagger em `/swagger` (só em desenvolvimento).

### 3. Frontend

```shell
cd Front/zurich-coffee-break
npm install
npm start
```

Abra `https://localhost:4200`. O certificado é autoassinado, e o navegador pede confirmação no primeiro acesso. As chamadas a `/api` são encaminhadas para a API.

### 4. Primeiro acesso

O administrador é `admin@br.zurich.com` e **nasce sem senha**. Para defini-la, use **recuperar senha** na tela de login. Sem SMTP configurado, o código aparece no console da API.

### 5. Configurar o Coffee Break

1. Os perfis `Facilities`, `CB Recebimento`, `CECO` e `Fornecedor` já vêm prontos, com suas permissões, conforme a matriz do [CoffeeBreak.md](CoffeeBreak.md#53-matriz-de-permissões).
2. Crie os usuários e vincule perfis, unidades e equipes. O usuário de fornecedor não tem unidade nem equipe: ele é vinculado na tela de Fornecedores.
3. Cadastre marcas, categorias, fornecedores, produtos, locais de evento e feriados. As migrations já trazem dois fornecedores de teste com produtos; falta vincular a eles os usuários.

Para popular um ambiente de desenvolvimento, há o script [seed-exemplo.sql](Back/04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql). Os pré-requisitos estão no cabeçalho dele.

4. Atribua `CB Recebimento` a quem confirma as entregas.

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

- Nenhuma conta do seed tem senha. Defina a do administrador por **recuperar senha**: a caixa `admin@br.zurich.com` precisa existir e receber o código.
- Não versione dumps do banco: eles levam senhas (hash), sessões e dados pessoais. O `.gitignore` recusa os `.sql` de `Scripts/` que não sejam `seed-*`.
- As migrations também criam dois fornecedores de teste e seus produtos: inative-os ou exclua-os.
- O PDF do pedido usa a fonte Consolas do Windows.
- O cache é em memória: a aplicação supõe uma única instância.
- O cancelamento automático de pedidos roda dentro da API: ela precisa ficar no ar.
- Defina as regras de LGPD para CPF, nascimento e histórico (retenção, eliminação, criptografia e quem consulta): veja o [User-Audit-Trail.md](User-Audit-Trail.md#17-segurança-e-lgpd).
- A lista completa de pendências está no [RBAC.md](RBAC.md).

## Documentação

| Documento | Conteúdo |
|---|---|
| [CoffeeBreak.md](CoffeeBreak.md) | Regras de negócio, permissões, API e telas do módulo Coffee Break, com [guia rápido de uso](CoffeeBreak.md#22-guia-rápido-quem-pode-fazer-o-quê) |
| [RBAC.md](RBAC.md) | Autenticação, autorização e menus |
| [ESPECIFICACAO.md](ESPECIFICACAO.md) | Especificação da base do backend |
| [OWASP.md](OWASP.md) | Proteção CSRF e sessão por cookie |
| [User-Audit-Trail.md](User-Audit-Trail.md) | Histórico de alterações do usuário: pedido, adaptações e implementação |
| [Step01.md](Step01.md) | Criação do projeto e preparo da máquina |
| [CLAUDE.md](CLAUDE.md) | Convenções para trabalhar no código |
