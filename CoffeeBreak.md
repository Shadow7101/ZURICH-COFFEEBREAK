# Coffee Break | Especificação funcional e técnica

**Versão:** 5.2 (acrescenta os feriados e os ajustes das telas)  
**Estado:** implementada (as decisões assumidas seguem abertas à revisão)  
**Origem:** versão inicial do `CoffeeBreak.md` (intenção e entidades), versão 4.0 (regras e validações) e o código do repositório.

> **Decisões assumidas (DA).** O que não estava na versão inicial foi preenchido com uma decisão assumida, marcada com **DA**. Ela vale como base para o código até ser alterada pelo responsável de negócio. As que mais mudam o desenho estão na [seção 20](#20-decisões-a-confirmar).

## Sumário

1. [Objetivo e escopo](#1-objetivo-e-escopo)
2. [Glossário](#2-glossário)
3. [Atores](#3-atores)
4. [Regras de negócio](#4-regras-de-negócio)
5. [Perfis, permissões e alcance](#5-perfis-permissões-e-alcance)
6. [Modelo de domínio](#6-modelo-de-domínio)
7. [Entidades em detalhe](#7-entidades-em-detalhe)
8. [Persistência](#8-persistência)
9. [Status e transições](#9-status-e-transições)
10. [Validações e cálculos](#10-validações-e-cálculos)
11. [Fluxos](#11-fluxos)
12. [API](#12-api)
13. [Mensagens de erro](#13-mensagens-de-erro)
14. [Notificações por e-mail](#14-notificações-por-e-mail)
15. [Telas](#15-telas)
16. [Implementação no projeto](#16-implementação-no-projeto)
17. [Testes e critérios de aceite](#17-testes-e-critérios-de-aceite)
18. [Entregas](#18-entregas)
19. [Orientações para quem implementar](#19-orientações-para-quem-implementar)
20. [Decisões a confirmar](#20-decisões-a-confirmar)
21. [Histórico do documento](#21-histórico-do-documento)

---

## 1. Objetivo e escopo

O módulo **Coffee Break** é utilizado pela equipe de **Facilities** para solicitar pedidos para eventos corporativos. Exemplos de eventos:

- uma reunião em um processo de admissão;
- um encontro entre corretores de câmbio para falar de resultados;
- uma festa de equipe.

Cada pedido registra o evento, o local de entrega, a unidade, a equipe, o fornecedor, os participantes, os itens, os valores e as decisões de aprovação.

### 1.1 Incluído na versão inicial

1. Cadastro de marcas, categorias e fornecedores, com vínculo fornecedor–unidade e usuários do fornecedor.
2. Cadastro de locais de evento, com o endereço de entrega.
3. Cadastro de produtos por fornecedor, com marca, categoria, unidade de medida, preço e limite por participante.
4. Rascunho de pedidos, com inclusão e remoção de itens e cálculo de totais.
5. Submissão, aprovação CECO, aprovação do fornecedor, rejeição, cancelamento e clonagem.
6. Listagem, filtros e histórico de decisões.
7. Inativação de cadastros, sem apagar o histórico.
8. Avisos por e-mail nas mudanças de status.

### 1.2 Fora do escopo

Pagamento, notas fiscais, estoque, acompanhamento de entrega em tempo real, integração com ERP, reserva de salas, orçamento por centro de custo, cupons, descontos, impostos, frete, múltiplas moedas, anexos e compra automática.

## 2. Glossário

| Termo | Significado neste documento |
|---|---|
| Facilities | Equipe que organiza os eventos e faz os pedidos. |
| CECO | Primeira aprovação, interna, feita pela equipe do pedido (RN-18). |
| Fornecedor | Empresa que vende os produtos. |
| Usuário de fornecedor | Usuário do sistema vinculado a um fornecedor em `Approver`. Tratado como externo. |
| Local de evento | Endereço onde o pedido é entregue. |
| Rascunho | Pedido ainda não submetido, editável. |
| Pedido pendente | Pedido aguardando CECO ou fornecedor. |
| Alcance | Conjunto de registros que o escopo de um privilégio permite ver ou alterar. |

## 3. Atores

| Ator | O que faz | Interno |
|---|---|---|
| Facilities | Mantém os cadastros, cria e submete pedidos, clona e cancela. | Sim |
| Aprovador CECO | Consulta e aprova ou rejeita pedidos das suas equipes. | Sim |
| Fornecedor | Mantém seus produtos; consulta, aprova ou rejeita pedidos do seu fornecedor. | Não |
| Administrador | Cria usuários, perfis e permissões; tem acesso total, salvo as restrições da RN-20 e RN-21. | Sim |

Um usuário interno pode acumular perfis. Um usuário de fornecedor não pode ter perfis internos.

## 4. Regras de negócio

### 4.1 Pedido e itens

| ID | Regra |
|---|---|
| RN-01 | **DA.** Um pedido tem **um único fornecedor**. Produtos de fornecedores diferentes exigem pedidos separados. |
| RN-02 | **DA.** Os dados do evento ficam no pedido. Cada pedido representa um evento; não há entidade `Event`. |
| RN-03 | Só se escolhem produtos depois de definido o fornecedor. Trocar o fornecedor apaga os itens do rascunho, após confirmação. |
| RN-04 | **DA.** Trocar a unidade do rascunho limpa a equipe e o local. Se o fornecedor não atender a nova unidade, limpa também o fornecedor e os itens, após confirmação. |
| RN-05 | O produto só pode ser escolhido se estiver ativo, o fornecedor estiver ativo e atender a unidade do pedido. |
| RN-06 | Todos os itens pertencem ao fornecedor do pedido. |
| RN-07 | Um produto aparece uma única vez por pedido; adicioná-lo de novo soma a quantidade. |
| RN-08 | O local deve estar ativo e pertencer à unidade do pedido. A equipe também deve pertencer a essa unidade. |
| RN-09 | Os participantes não podem passar da capacidade do local. |
| RN-10 | **DA.** `MaximumQuantity = QuantityOfPerson × QuantityPerPerson`, por produto. A quantidade do item não pode passar desse máximo. Não há quantidade sugerida. |
| RN-11 | `ItemTotal = Quantity × UnitPrice`; o total do pedido é a soma dos itens, em aritmética decimal. |
| RN-12 | **DA.** Moeda única: `BRL`. |
| RN-13 | Preços e totais são calculados pelo servidor. O rascunho usa o preço vigente; na **submissão**, preço, nome e unidade de medida são copiados para o item e não mudam mais. |
| RN-14 | A submissão exige pedido completo, com ao menos um item e todos os itens válidos. |

### 4.2 Prazos

| ID | Regra |
|---|---|
| RN-15 | **DA.** Antecedência mínima de **3 dias úteis completos** entre a submissão e o evento, sem contar o dia da submissão nem o do evento. Sábados, domingos e os feriados cadastrados não são dias úteis. |
| RN-16 | **DA.** Depois de iniciado o evento, só o Administrador e o Facilities ainda aprovam a etapa do fornecedor; os demais apenas rejeitam. |

### 4.3 Aprovação, cancelamento e edição

| ID | Regra |
|---|---|
| RN-17 | Fluxo sequencial: rascunho → CECO → fornecedor → aprovado → recebido. |
| RN-18 | **DA.** A aprovação **CECO** é feita por um usuário da **mesma equipe do pedido** com o direito de **Aprovar** pedidos. Acesso só pela unidade não basta. |
| RN-19 | A aprovação do fornecedor é feita por um usuário vinculado ao fornecedor em `Approver`, com o direito de Aprovar. |
| RN-20 | Ninguém aprova nem rejeita o pedido que criou, exceto o Administrador e o Facilities, nas duas etapas. |
| RN-21 | **DA.** O Administrador e o Facilities decidem a etapa CECO mesmo fora da equipe, e a etapa do fornecedor no lugar dele. Na aprovação pelo fornecedor a justificativa é obrigatória, e o histórico marca "em nome do fornecedor". |
| RN-22 | **DA.** A submissão é bloqueada se não houver aprovador possível: outro usuário ativo da equipe com o direito de Aprovar e outro usuário ativo do fornecedor com o mesmo direito. Administrador e Facilities não contam. |
| RN-23 | Depois de submetido, o conteúdo do pedido não é editado. A correção é feita por um novo pedido, normalmente por **clonagem**. |
| RN-24 | Rejeição e cancelamento exigem justificativa. Ambos são definitivos. |
| RN-25 | Rascunhos e pedidos pendentes são cancelados por quem os criou, pelo Administrador ou pelo Facilities. |
| RN-26 | **DA.** Pedido aprovado só é cancelado pelo Administrador ou pelo Facilities. Pedido recebido ou rejeitado não é cancelado. |
| RN-27 | Cancelar um pedido aprovado não garante que o fornecedor cancelou o serviço: o sistema avisa o fornecedor por e-mail, e a confirmação é tratada fora do sistema. |

### 4.3.1 Recebimento e cancelamento automático

| ID | Regra |
|---|---|
| RN-35 | O **recebimento** confirma a entrega física de um pedido aprovado, que passa a **Recebido**, estado final. Exige o direito de **Receber** pedidos, que o Administrador, o Facilities e o perfil Coffee Break Recebimento têm, em qualquer unidade ou equipe. |
| RN-36 | O recebimento só é confirmado a partir da data do evento, com observação opcional, e quem criou o pedido é avisado por e-mail. Usuário de fornecedor não recebe. |
| RN-37 | Quem tem o direito de Receber enxerga os pedidos aprovados e recebidos de todas as unidades. |
| RN-38 | Pedido **aguardando CECO** a menos de 24 horas (corridas) do evento é cancelado pelo sistema, com a justificativa no histórico e o autor "Sistema". Quem criou e os aprovadores CECO são avisados. A verificação roda ao subir a API e a cada 15 minutos, e a aprovação CECO é recusada dentro desse prazo. |

### 4.4 Cadastros e acesso

| ID | Regra |
|---|---|
| RN-28 | **DA.** Só Facilities define o limite por participante (`QuantityPerPerson`). O produto criado pelo fornecedor começa com limite 1, e o fornecedor não o altera. |
| RN-29 | O usuário de fornecedor só vê e altera dados do próprio fornecedor. |
| RN-30 | Cadastros usados em pedidos não são excluídos, apenas inativados. Inativar não altera pedidos nem os valores já copiados. |
| RN-31 | Cada mudança de status é registrada no histórico, com autor e instante do servidor, na mesma transação. |
| RN-32 | **DA.** Marcas, categorias, fornecedores e produtos são **catálogos globais**: todo usuário interno com permissão vê todos, qualquer que seja o escopo. |
| RN-33 | **DA.** Locais de evento e vínculos fornecedor–unidade seguem o alcance por unidade: só se altera o que pertence a uma unidade alcançada. |
| RN-34 | **DA.** Inativar fornecedor ou produto depois da submissão não impede a aprovação do pedido; Facilities pode cancelá-lo. |

## 5. Perfis, permissões e alcance

Dois perfis são de fábrica e identificados pelo Id, como o Administrador: **Facilities** (administra o módulo, com todas as ações em todas as unidades) e **Coffee Break Recebimento** (Listar, Consultar e Receber pedidos). Não podem ser excluídos nem dados a usuário de fornecedor. O módulo também acrescenta a ação **Receber** (7). Fora eles, o sistema não tem papéis fixos por nome. Um **perfil** recebe **privilégios** (recurso × ação × escopo), e o Administrador tem acesso total. Os perfis abaixo são criados na tela de perfis, e suas permissões, na tela de permissões.

### 5.1 Ação nova: Aprovar

Hoje existem Listar (1), Consultar (2), Criar (3), Alterar (4) e Excluir (5). O módulo acrescenta **Aprovar**:

```csharp
// Seed/Menus.cs
new SecurityAction { Id = 6, Name = "Approve", Description = "Aprovar ou rejeitar registros" }

// Model/More/AccessConstants.cs
public const int List = 1, Read = 2, Create = 3, Update = 4, Delete = 5, Approve = 6;
```

Antes de gerar a migration, confirme que não há no banco uma ação criada com o id 6. Verifique também se a grade de permissões e o serviço de acesso do Angular tratam uma sexta ação.

### 5.2 Módulo e recursos (seed)

Módulo **Coffee Break**, id `7a1f0c52-3b9d-4e6a-8c41-4d4f44550005`, ícone `local_cafe`, ordem 1.

| Recurso | URL | Id (sufixo de `7a1f0c52-3b9d-4e6a-8c41-`) | Ícone | No menu |
|---|---|---|---|---|
| Pedidos | `/orders` | `524500000018` | `receipt_long` | Sim |
| Produtos | `/products` | `524500000019` | `inventory_2` | Sim |
| Fornecedores | `/suppliers` | `524500000020` | `store` | Sim |
| Locais de evento | `/event-locations` | `524500000021` | `place` | Sim |
| Marcas | `/brands` | `524500000022` | `sell` | Sim |
| Categorias | `/categories` | `524500000023` | `category` | Sim |
| Vínculos fornecedor–unidade | `/supplier-units` | `524500000024` | `link` | Não |
| Usuários do fornecedor | `/supplier-users` | `524500000025` | `badge` | Não |

Cada URL entra também em `ResourceKeys`.

### 5.3 Matriz sugerida (DA)

L = Listar, R = Consultar, C = Criar, U = Alterar, D = Excluir, A = Aprovar. Entre parênteses, o escopo.

| Recurso | Facilities | Aprovador CECO | Fornecedor |
|---|---|---|---|
| Pedidos | L R C U D (Unidade ou Todos) | L R A (Equipe) | L R A (Próprio) |
| Produtos | L R C U D | L R | L R C U (Próprio) |
| Fornecedores | L R C U D | — | L R (Próprio) |
| Locais de evento | L R C U D (Unidade ou Todos) | L R (Equipe) | — |
| Marcas | L R C U D | L R | L R |
| Categorias | L R C U D | L R | L R |
| Vínculos fornecedor–unidade | L R C U D (Unidade ou Todos) | — | — |
| Usuários do fornecedor | L R C D | — | — |

- Para o usuário de fornecedor, o escopo gravado não amplia o alcance: o vínculo em `Approver` sempre limita (RN-29).
- Facilities **não precisa** de permissão em Unidades, Equipes ou Usuários: as listas de seleção vêm de rotas próprias do módulo ([seção 12.4](#124-listas-de-seleção)).
- **DA.** Inicialmente só Facilities cria pedidos. Para liberar outras pessoas, basta dar o privilégio ao perfil delas.
- O Administrador cria os usuários (inclusive os de fornecedores); Facilities os vincula ao fornecedor.

### 5.4 Alcance dos pedidos

Pedidos **não** seguem a regra de autoria dos cadastros. O alcance é definido em `ScopeQueries`, pela equipe e unidade do pedido:

| Situação | Pedidos visíveis |
|---|---|
| Escopo Próprio | Os que o usuário criou |
| Escopo Equipe | Os próprios e os das suas equipes |
| Escopo Unidade | Os anteriores e os das suas unidades |
| Escopo Todos | Todos |
| Usuário de fornecedor | Somente os do seu fornecedor **que já passaram pela aprovação CECO** (há um `ApproveCeco` no histórico) |

Consulta fora do alcance responde 404; alteração fora do alcance, 403 (404 para o Administrador), como no restante do sistema.

Unidades, equipes e locais que o usuário pode colocar em um pedido:

| Escopo do privilégio Criar | Unidades | Equipes |
|---|---|---|
| Equipe | As unidades das suas equipes | Só as suas equipes |
| Unidade | As suas unidades | Todas das suas unidades e as suas |
| Todos | Todas | Todas |

Criar pedido exige escopo mínimo **Equipe**.

### 5.5 Autorização por operação

| Operação | Privilégio em `/orders` | Condições adicionais |
|---|---|---|
| Listar, consultar, histórico | List / Read | Alcance (5.4) |
| Criar e clonar | Create | Unidade e equipe no alcance; clonar exige também Read na origem |
| Editar rascunho e itens | Update | Status `Draft`, alcance |
| Submeter | Update | Status `Draft`, alcance |
| Aprovar ou rejeitar (CECO) | Approve | RN-18, RN-20, RN-21, RN-38 |
| Aprovar ou rejeitar (fornecedor) | Approve | RN-16, RN-19, RN-20, RN-21 |
| Cancelar rascunho ou pendente | Ser o criador, ou Administrador ou Facilities | RN-25 |
| Cancelar aprovado | Administrador ou Facilities | RN-26 |
| Confirmar recebimento | Receive | RN-35, RN-36 |

### 5.6 Usuário de fornecedor

Um usuário é de fornecedor quando existe ao menos um registro dele em `Approver`. As regras abaixo alteram cadastros **já existentes** no sistema:

| Onde | Regra |
|---|---|
| Vincular ao fornecedor | Recusar usuário com unidade, equipe, o perfil Administrador ou o perfil `Usuário` (que dá acesso a dados internos). |
| `UserUnitRepository`, `UserTeamRepository` | Recusar vínculo para usuário de fornecedor. |
| `UserRoleRepository` | Recusar os perfis Administrador e `Usuário` para usuário de fornecedor. |
| `UserRepository` | Recusar marcar como administrador; ao excluir o usuário, remover os vínculos em `Approver`. |

## 6. Modelo de domínio

Namespace: `CoffeeBreak.Domain.Model.Entities.CoffeeBreak`.

```mermaid
erDiagram
    Brand ||--o{ Product : classifica
    Category ||--o{ Product : agrupa
    Supplier ||--o{ Product : vende
    Supplier ||--o{ SupplierUnit : atende
    Unit ||--o{ SupplierUnit : "é atendida"
    Supplier ||--o{ Approver : possui
    User ||--o{ Approver : representa
    Unit ||--o{ EventLocation : usa
    Unit ||--o{ Order : "pertence a"
    Team ||--o{ Order : "responde por"
    EventLocation ||--o{ Order : recebe
    Supplier ||--o{ Order : fornece
    Order ||--o{ OrderItem : contem
    Product ||--o{ OrderItem : "é pedido"
    Order ||--o{ OrderApprovalHistory : registra
    User ||--o{ OrderApprovalHistory : decide
```

| Entidade | Nome | Identidade | Herda `BaseEntity` | Exclusão |
|---|---|---|---|---|
| `Brand` | Marca do produto | `Id` | Sim | Lógica |
| `Category` | Categoria do produto | `Id` | Sim | Lógica |
| `Supplier` | Fornecedor | `Id` | Sim | Lógica |
| `SupplierUnit` | Unidades atendidas | `(SupplierId, UnitId)` | Não | Física |
| `Approver` | Usuários do fornecedor | `(SupplierId, UserId)` | Não | Física |
| `EventLocation` | Local de entrega | `Id` | Sim | Lógica |
| `Product` | Produto negociado | `Id` | Sim | Lógica |
| `Order` | Pedido | `Id` | Sim | Nunca (cancela) |
| `OrderItem` | Item do pedido | `Id` | Não | Física, só em rascunho |
| `OrderApprovalHistory` | Histórico de decisões | `Id` | Não | Nunca |

`BaseEntity`, `IAuditableEntity`, `User`, `Unit`, `Team`, `State` e `Country` já existem e são reutilizados. `State` e `Country` têm chave inteira.

`BaseEntity` fornece `Id`, `CreatedAt`, `CreatedById`, `UpdatedAt`, `UpdatedById`, `DeletedAt`, `DeletedById`, `IsDeleted`, `IsActive` e `RowVersion`.

### 6.1 Classes

```csharp
public class Brand : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class Category : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class Supplier : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<Approver> Approvers { get; set; } = [];
    public ICollection<SupplierUnit> Units { get; set; } = [];
    public ICollection<Product> Products { get; set; } = [];
}

public class SupplierUnit
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}

public class Approver
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}

public class EventLocation : BaseEntity, IAuditableEntity
{
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string? Complement { get; set; }
    public string City { get; set; } = string.Empty;
    public int StateId { get; set; }
    public State? State { get; set; }
    public int CountryId { get; set; }
    public Country? Country { get; set; }
    public int MaxPeople { get; set; }
}

public class Product : BaseEntity, IAuditableEntity
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid BrandId { get; set; }
    public Brand? Brand { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
    public int QuantityPerPerson { get; set; } = 1;
    public UnitOfMeasure UnitOfMeasure { get; set; } = UnitOfMeasure.Unit;
}

public enum UnitOfMeasure { Unit = 1, Package = 2, Tray = 3, Liter = 4 }

public class Order : BaseEntity, IAuditableEntity
{
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public Guid? TeamId { get; set; }
    public Team? Team { get; set; }
    public Guid? EventLocationId { get; set; }
    public EventLocation? EventLocation { get; set; }
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    public int? QuantityOfPerson { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledById { get; set; }
    public User? CancelledBy { get; set; }
    public Guid? ClonedFromOrderId { get; set; }
    public Order? ClonedFromOrder { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderApprovalHistory> History { get; set; } = [];
}

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string? ProductName { get; set; }
    public UnitOfMeasure? UnitOfMeasure { get; set; }
}

public class OrderApprovalHistory
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public ApprovalAction Action { get; set; }
    public OrderStatus FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public Guid ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public string? Reason { get; set; }
    public DateTime OccurredAt { get; set; }
}

public enum ApprovalAction { Submit = 1, ApproveCeco = 2, ApproveSupplier = 3, Reject = 4, Cancel = 5 }
```

Os identificadores são em inglês, como no projeto. A tela exibe `Unit` como "Unidade", `Package` como "Pacote", `Tray` como "Bandeja" e `Liter` como "Litro".

## 7. Entidades em detalhe

Todo texto é gravado sem espaços nas pontas; texto opcional em branco é gravado como nulo.

### 7.1 `Brand` e `Category`

| Campo | Tipo | Obrigatório | Regra |
|---|---|---|---|
| `Name` | texto | Sim | 2 a 80; único entre os não excluídos. |
| `Description` | texto | Não | Até 255. |

Categorias são planas (sem pai e filho). Exclusão bloqueada se houver produto.

### 7.2 `Supplier`

| Campo | Tipo | Obrigatório | Regra |
|---|---|---|---|
| `Name` | texto | Sim | 2 a 150. Nome fantasia. |
| `LegalName` | texto | Sim | 2 a 200. Razão social. |
| `Cnpj` | texto(14) | Sim | Único; ver 10.3. |
| `Phone` | texto | Não | Até 20. |
| `Email` | texto | Sim | Formato válido, até 254. |
| `Description` | texto | Não | Até 2000. |

Inativo não recebe novas submissões. Exclusão bloqueada se houver produto, pedido ou usuário vinculado.

### 7.3 `SupplierUnit` e `Approver`

- Chaves compostas, exclusão restrita das referências, sem duplicidade.
- Remover um `SupplierUnit` impede novos pedidos da combinação, sem afetar os existentes.
- `Approver` identifica os usuários do fornecedor. O que cada um pode fazer vem dos privilégios do perfil.
- Remover o vínculo não altera decisões já registradas.

### 7.4 `EventLocation`

É o **endereço onde o pedido é entregue**. Pode ficar fora do prédio da unidade, como em uma festa em salão alugado.

| Campo | Tipo | Obrigatório | Regra |
|---|---|---|---|
| `UnitId` | guid | Sim | Unidade que usa o local. |
| `Name` | texto | Sim | 2 a 150; único por unidade. |
| `Location` | texto | Sim | Logradouro, até 200. |
| `Number` | texto | Sim | Número do endereço, até 20 (aceita `S/N`). |
| `Complement` | texto | Não | Até 200: andar, sala, bloco, referência. |
| `City` | texto | Sim | Até 80. |
| `StateId` | inteiro | Sim | `CountryId` é preenchido pelo estado, como em `Unit`. |
| `MaxPeople` | inteiro | Sim | 1 a 100000. |

Exclusão bloqueada se houver pedido.

### 7.5 `Product`

| Campo | Tipo | Obrigatório | Regra |
|---|---|---|---|
| `SupplierId` | guid | Sim | Não muda depois do cadastro. |
| `BrandId`, `CategoryId` | guid | Sim | Devem existir e estar ativas. |
| `Name` | texto | Sim | 2 a 150; único por fornecedor. |
| `Description` | texto | Não | Até 2000. |
| `UnitPrice` | decimal(18,2) | Sim | Maior ou igual a zero. |
| `QuantityPerPerson` | inteiro | Sim | 1 a 1000; só Facilities altera. |
| `UnitOfMeasure` | enum | Sim | Ver 6.1. |

Exclusão bloqueada se houver item de pedido. `EventLocationId`, `DateOfEvent` e `Time`, da versão inicial, não existem no produto: local, data e hora são do pedido.

### 7.6 `Order`

| Campo | No rascunho | Regra |
|---|---|---|
| `Number` | Obrigatório | Gerado pelo servidor na criação; ver 10.4. |
| `Title` | Obrigatório | 2 a 120. Nome do evento, exibido na listagem e nos e-mails. |
| `Description` | Opcional | Até 2000. |
| `UnitId` | Obrigatório | Define o alcance e o que pode ser escolhido. |
| `TeamId`, `EventLocationId`, `SupplierId` | Opcional | Obrigatórios na submissão. |
| `EventDate`, `EventStartTime` | Opcional | Hora local do evento; obrigatórios na submissão. |
| `QuantityOfPerson` | Opcional | 1 a `MaxPeople`; obrigatório na submissão. |
| `TotalAmount` | Calculado | Nunca aceito do cliente. |
| `SubmittedAt` | Nulo | UTC, preenchido na submissão. |
| Campos de cancelamento | Nulos | Preenchidos no cancelamento. |
| `ClonedFromOrderId` | Opcional | Pedido de origem. |

A data de criação é o `CreatedAt` (substitui o `Date` da versão inicial), e o criador é o `CreatedById`, sempre tirado da sessão. O controle de concorrência é o `RowVersion`. Campo ausente fica nulo, nunca `Guid.Empty`.

### 7.7 `OrderItem`

- Par `(OrderId, ProductId)` único.
- `Quantity` maior que zero e até o máximo da RN-10.
- No rascunho, `UnitPrice` e `TotalPrice` são recalculados com o preço vigente; `ProductName` e `UnitOfMeasure` ficam nulos.
- Na submissão, os quatro são gravados de forma definitiva.
- Alterar item também atualiza `UpdatedAt` do pedido, mudando o `RowVersion`.

### 7.8 `OrderApprovalHistory`

- Só recebe inclusões.
- `Reason` obrigatório em `Reject` e `Cancel`, de 10 a 2000 caracteres.
- `OccurredAt` em UTC, do servidor.

### 7.9 `Holiday` (feriado)

Cadastro do módulo **Administração**, fora do módulo Coffee Break, usado no cálculo da antecedência ([seção 10.2](#102-datas-e-dias-úteis)).

| Campo | Regra |
|---|---|
| `Date` | Obrigatória; uma por feriado ativo ou inativo não excluído. |
| `Name` | Obrigatório, 2 a 80 caracteres. |
| `IsActive` | Feriado inativo não é considerado. |

Vale para todas as unidades: não há distinção por estado ou cidade, nem repetição anual.

## 8. Persistência

### 8.1 Tabelas

A chave primária segue o padrão `<Entidade>Id`. Entidades auditáveis usam `EntityConfiguration.Configure` (não `ConfigureCatalog`, que torna a descrição obrigatória).

| Tabela | Chave | Índices |
|---|---|---|
| `Brands` | `BrandId` | Único `Name` onde `[IsDeleted] = 0` |
| `Categories` | `CategoryId` | Único `Name` onde `[IsDeleted] = 0` |
| `Suppliers` | `SupplierId` | Único `Cnpj` onde `[IsDeleted] = 0` |
| `SupplierUnits` | `(SupplierId, UnitId)` | `UnitId` |
| `Approvers` | `(SupplierId, UserId)` | `UserId` |
| `EventLocations` | `EventLocationId` | Único `(UnitId, Name)` onde `[IsDeleted] = 0` |
| `Products` | `ProductId` | Único `(SupplierId, Name)` onde `[IsDeleted] = 0`; `(SupplierId, IsActive)` |
| `Orders` | `OrderId` | Único `Number`; `(Status, UnitId)`; `(SupplierId, Status)`; `(CreatedById, CreatedAt)`; `TeamId` |
| `OrderItems` | `OrderItemId` | Único `(OrderId, ProductId)` |
| `OrderApprovalHistory` | `OrderApprovalHistoryId` | `(OrderId, OccurredAt)` |
| `Holidays` | `HolidayId` | Único `Date` onde `[IsDeleted] = 0` |

- Todas as FKs com `DeleteBehavior.Restrict`, exceto `OrderItems` → `Orders`, em cascata.
- Configurar os dois lados de cada relacionamento, para o EF não criar colunas `...Id1`.
- Valores monetários em `decimal(18,2)`; `DateOnly` em `date`; `TimeOnly` em `time(0)`.
- Enums gravados como inteiro.

### 8.2 Sequência do número do pedido

```csharp
modelBuilder.HasSequence<int>("OrderNumbers").StartsAt(1).IncrementsBy(1);
```

Falhas de gravação podem deixar lacunas na numeração; isso é aceito.

### 8.3 Impacto em cadastros existentes

| Cadastro | Mudança |
|---|---|
| Unidade | Bloquear exclusão se houver pedido, local ou fornecedor vinculado. |
| Equipe | Bloquear exclusão se houver pedido. |
| Usuário e vínculos | Regras da seção 5.6. |

### 8.4 Migração de dados

Não há dados a migrar: nenhuma tabela do módulo existe hoje. A migration apenas inclui as 10 tabelas, a sequência, a ação Aprovar, o módulo e os recursos no seed. Marcas, categorias e perfis são cadastrados pelas telas.

A migration `Feriados`, posterior, inclui a tabela `Holidays` e o recurso `/holidays` (`524500000026`, módulo Administração). Nenhum feriado vem no seed.

**Dados de exemplo (desenvolvimento).** `Back/04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql` preenche as tabelas do módulo que estiverem vazias. Não faz parte das migrations; os pedidos dependem dos usuários de teste descritos no cabeçalho do script.

## 9. Status e transições

```csharp
public enum OrderStatus
{
    Draft = 1,
    PendingCECOApproval = 2,
    PendingSupplierApproval = 3,
    Approved = 5,
    Rejected = 6,
    Received = 7,
    Cancelled = 9
}
```

| Valor | Na tela |
|---|---|
| `Draft` | Rascunho |
| `PendingCECOApproval` | Aguardando CECO |
| `PendingSupplierApproval` | Aguardando fornecedor |
| `Approved` | Aprovado |
| `Rejected` | Rejeitado |
| `Received` | Recebido |
| `Cancelled` | Cancelado |

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> PendingCECOApproval : submeter
    Draft --> Cancelled : cancelar
    PendingCECOApproval --> PendingSupplierApproval : aprovar
    PendingCECOApproval --> Rejected : rejeitar
    PendingCECOApproval --> Cancelled : cancelar
    PendingSupplierApproval --> Approved : aprovar
    PendingSupplierApproval --> Rejected : rejeitar
    PendingSupplierApproval --> Cancelled : cancelar
    Approved --> Cancelled : cancelamento administrativo
    Approved --> Received : confirmar recebimento
```

| Origem | Ação | Destino | Quem | Condições |
|---|---|---|---|---|
| `Draft` | Submeter | `PendingCECOApproval` | Quem pode alterar | RN-14, RN-15, RN-22 |
| `Draft` | Cancelar | `Cancelled` | RN-25 | Justificativa |
| `PendingCECOApproval` | Aprovar | `PendingSupplierApproval` | RN-18, RN-21 | RN-16, RN-20 |
| `PendingCECOApproval` | Rejeitar | `Rejected` | RN-18, RN-21 | Justificativa, RN-20 |
| `PendingSupplierApproval` | Aprovar | `Approved` | RN-19 | RN-16, RN-20 |
| `PendingSupplierApproval` | Rejeitar | `Rejected` | RN-19 | Justificativa, RN-20 |
| Pendente | Cancelar | `Cancelled` | RN-25 | Justificativa |
| `Approved` | Cancelar | `Cancelled` | RN-26 | Justificativa e aviso ao fornecedor |
| `Approved` | Confirmar recebimento | `Received` | RN-35 | RN-36 |
| `PendingCECOApproval` | Prazo vencido | `Cancelled` | Sistema | RN-38 |

`Received`, `Rejected` e `Cancelled` são finais. Toda transição confere o status e o `RowVersion`. Repetir o comando com a versão antiga responde 409 e não duplica o histórico.

Se um pedido pendente ficar sem aprovador (usuário inativado ou removido da equipe), ele permanece no status; a tela informa a falta, e o Administrador pode agir na etapa CECO, ou quem tem direito pode cancelar.

## 10. Validações e cálculos

### 10.1 Participantes e quantidades

| ID | Momento | Validação | Em caso de falha |
|---|---|---|---|
| VAL-01 | Submissão | `QuantityOfPerson > 0` | Bloquear a submissão. |
| VAL-02 | Cadastro de produto | `QuantityPerPerson > 0` | Recusar a gravação. |
| VAL-03 | Inclusão ou edição de item | `Quantity > 0` | Recusar a quantidade. |
| VAL-04 | Inclusão, edição e submissão | `Quantity <= MaximumQuantity` | Informar o limite e recusar. Sem participantes informados, conferir na submissão. |
| VAL-05 | Submissão | `QuantityOfPerson <= MaxPeople` | Bloquear a submissão. |
| VAL-06 | Alteração de participantes | Recalcular o máximo dos itens | Manter as quantidades, sinalizar o excesso e bloquear a submissão. |
| VAL-07 | Alteração de item | Fornecedor, disponibilidade e limite | Recusar produto inelegível. |
| VAL-08 | Mudança de limite no catálogo | Revalidar rascunhos ao ler, editar ou submeter | Pedidos submetidos não mudam. |
| VAL-09 | Produto já presente | Somar e validar a soma | Recusar soma acima do máximo. |
| VAL-10 | Submissão | Recalcular com os dados atuais e conferir a versão | Bloquear se o pedido mudou ou se um item ficou inválido. |
| VAL-11 | Clonagem | Consultar preços e limites atuais | Sinalizar itens indisponíveis ou excedentes. |

```csharp
public static bool IsValidQuantity(int quantityOfPerson, int quantityPerPerson, int requestedQuantity)
{
    if (quantityOfPerson <= 0 || quantityPerPerson <= 0 || requestedQuantity <= 0)
        return false;

    return requestedQuantity <= (long)quantityOfPerson * quantityPerPerson;
}
```

Exemplo com 20 participantes:

| Produto | Limite por pessoa | Máximo | Preço | Quantidade | Total |
|---|---|---|---|---|---|
| Pão de queijo | 3 | 60 | 4,50 | 60 | 270,00 |
| Suco | 1 | 20 | 12,90 | 20 | 258,00 |
| **Pedido** | | | | | **528,00** |

Com 61 pães de queijo, o item é recusado. Se os participantes caírem para 10, o rascunho mantém os valores, exibe o erro nos dois itens e não pode ser submetido.

### 10.2 Datas e dias úteis

- Instantes de auditoria são gravados em UTC (`DateTime`), como no restante do sistema.
- `EventDate` e `EventStartTime` são hora local e não são convertidos isoladamente.
- **DA.** Fuso `America/Sao_Paulo` para todos os eventos; dias úteis de segunda a sexta, exceto os feriados ativos do cadastro (Administração → Feriados), que valem para todas as unidades.
- Só os feriados posteriores ao dia da submissão entram na contagem; a data do próprio evento pode cair em feriado ou fim de semana.
- "Hoje" é a data do servidor convertida para o fuso do evento.

```csharp
public static DateOnly EarliestEventDate(DateOnly submission, int businessDays)
{
    var date = submission;
    var counted = 0;
    while (counted < businessDays)
    {
        date = date.AddDays(1);
        if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            counted++;
    }
    return date.AddDays(1);
}
```

| Submissão | Dias úteis contados | Primeira data aceita |
|---|---|---|
| Segunda, 04/01/2027 | 05, 06, 07 | Sexta, 08/01 |
| Quinta, 07/01/2027 | 08, 11, 12 | Quarta, 13/01 |
| Sexta, 08/01/2027 | 11, 12, 13 | Quinta, 14/01 |
| Sábado, 09/01/2027 | 11, 12, 13 | Quinta, 14/01 |
| Quinta, 28/01/2027 | 29/01, 01/02, 02/02 | Quarta, 03/02 |
| Quarta, 30/12/2026 | 31/12, 01/01, 04/01 | Terça, 05/01 (sem 01/01 cadastrado; com o feriado, o mínimo passa a 06/01) |

O evento pode cair em fim de semana, desde que os 3 dias úteis estejam completos antes dele.

### 10.3 CNPJ

Armazenado com 14 caracteres, sem pontuação e em maiúsculas. Aceita o formato **alfanumérico**: 12 caracteres `A–Z`/`0–9` e 2 dígitos verificadores, calculados pelo módulo 11, com o valor de cada caractere igual ao código ASCII menos 48.

```csharp
public static bool IsValidCnpj(string value)
{
    var cnpj = new string(value.Where(c => c is not ('.' or '/' or '-' or ' ')).ToArray()).ToUpperInvariant();
    if (!Regex.IsMatch(cnpj, "^[0-9A-Z]{12}[0-9]{2}$") || cnpj.Distinct().Count() == 1)
        return false;

    return cnpj[12] - '0' == Digit(cnpj, 12) && cnpj[13] - '0' == Digit(cnpj, 13);

    static int Digit(string cnpj, int length)
    {
        var sum = 0;
        var weight = 2;
        for (var i = length - 1; i >= 0; i--)
        {
            sum += (cnpj[i] - '0') * weight;
            weight = weight == 9 ? 2 : weight + 1;
        }
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
```

Exemplos válidos para testes: `11.222.333/0001-81` e `12.ABC.345/01DE-35`.

### 10.4 Número do pedido

`CB-AAAA-NNNNNN`: `AAAA` é o ano da criação no fuso do evento; `NNNNNN` vem da sequência `OrderNumbers`, com zeros à esquerda e sem reinício anual. Exemplo: `CB-2027-000042`.

## 11. Fluxos

### 11.1 Cadastros

1. Facilities cadastra marcas e categorias.
2. Facilities cadastra o fornecedor e as unidades que ele atende.
3. O Administrador cria os usuários do fornecedor, com o perfil Fornecedor.
4. Facilities vincula esses usuários ao fornecedor.
5. O fornecedor cadastra seus produtos, com preço e unidade de medida.
6. Facilities revisa os produtos e define o limite por participante.
7. Facilities cadastra os locais de evento.

### 11.2 Criação do pedido

1. Facilities escolhe a unidade, dentro do seu alcance, e informa o título do evento. O rascunho já pode ser salvo.
2. Escolhe a equipe da unidade.
3. Escolhe o local de evento, a data, a hora e os participantes.
4. Escolhe um fornecedor que atenda a unidade.
5. Adiciona produtos; o sistema mostra limites e preços estimados.
6. Salva o rascunho ou submete.

### 11.3 Submissão

Em uma única transação:

1. Conferir permissão, alcance, status `Draft` e versão.
2. Validar campos obrigatórios e a consistência entre unidade, equipe, local e fornecedor.
3. Validar antecedência, capacidade e existência de aprovadores.
4. Revalidar cada item e copiar preço, nome e unidade de medida.
5. Calcular o total, preencher `SubmittedAt`, mudar o status e registrar o histórico.

Todas as falhas encontradas nos passos 2 a 4 são devolvidas de uma vez, para o usuário corrigir tudo. Após o commit, enviar o e-mail.

### 11.4 Aprovação

1. Os aprovadores CECO da equipe recebem um e-mail, consultam o pedido e aprovam ou rejeitam.
2. Aprovado, os usuários do fornecedor com direito de aprovar recebem o e-mail e decidem.
3. Quem criou o pedido é avisado da aprovação final ou da rejeição.

Basta a decisão de **um** aprovador por etapa.

### 11.5 Cancelamento

1. Quem tem o direito informa a justificativa.
2. O servidor confere status, permissão e versão e grava o cancelamento e o histórico.
3. Se o pedido estava aprovado, o fornecedor é avisado por e-mail (RN-27). Se estava aguardando o fornecedor, ele também é avisado.

### 11.6 Clonagem

- Exige acesso ao pedido de origem e o direito de criar pedidos.
- Gera novo `Id` e `Number`, em `Draft`, com o usuário atual como criador.
- Copia título, descrição, unidade, equipe, local, fornecedor, participantes, data, hora e itens.
- Não copia histórico, datas de submissão ou cancelamento nem preços congelados.
- Se a unidade de origem estiver fora do alcance de quem clona, a clonagem é recusada.
- O que ficou inelegível (equipe, local, fornecedor, produto ou quantidade) é sinalizado para correção. A antecedência mínima continua valendo.

## 12. API

Segue as convenções do projeto: sessão em cookie, `X-CSRF-Token` em toda gravação, listagem paginada (`page`, `pageSize` 20, máximo 100, `search`, `sort`, `descending`), criação com 201 e `{ "id": ... }`, alteração com 204, `version` obrigatória na alteração e erros em `ProblemDetails`.

### 12.1 Cadastros

| Rota | Métodos | Busca (`search`) | Filtros |
|---|---|---|---|
| `/api/brands` | CRUD | nome | — |
| `/api/categories` | CRUD | nome | — |
| `/api/suppliers` | CRUD | nome, razão social, CNPJ | `unitId` |
| `/api/event-locations` | CRUD | nome, logradouro, cidade | `unitId` |
| `/api/products` | CRUD | nome, marca, categoria | `supplierId`, `categoryId`, `brandId` |
| `/api/supplier-units` | listar, consultar, criar, excluir | fornecedor, unidade | `supplierId` |
| `/api/supplier-users` | listar, consultar, criar, excluir | usuário, fornecedor | `supplierId` |

As duas últimas usam chave composta `{supplierId}/{id}`. `GET /api/supplier-users/candidates?search=` lista usuários ativos que podem ser vinculados (sem unidade, equipe ou perfis vedados), só com id, nome e e-mail.

`/api/holidays` é um CRUD (busca por nome; ordena por data, ou pelo nome com `sort=name`). Gravar exige escopo **Todos**; sem privilégio concedido, só o Administrador acessa.

### 12.2 Pedidos

| Método e rota | Corpo | Resposta |
|---|---|---|
| `GET /api/orders` | — | Página de `OrderShort` |
| `GET /api/orders/{id}` | — | `OrderResponse` |
| `POST /api/orders` | `OrderRequest` | 201 `{ "id" }` |
| `PUT /api/orders/{id}` | `OrderRequest` com `version` | 204 |
| `POST /api/orders/{id}/items` | `{ productId, quantity, version }` | `OrderResponse` |
| `PUT /api/orders/{id}/items/{itemId}` | `{ quantity, version }` | `OrderResponse` |
| `DELETE /api/orders/{id}/items/{itemId}` | `{ version }` | `OrderResponse` |
| `POST /api/orders/{id}/submit` | `{ version }` | 204 |
| `POST /api/orders/{id}/approve` | `{ reason?, version }` | 204; a etapa vem do status atual; `reason` obrigatório no lugar do fornecedor |
| `POST /api/orders/{id}/receive` | `{ reason?, version }` | 204; `reason` é a observação |
| `POST /api/orders/{id}/reject` | `{ reason, version }` | 204 |
| `POST /api/orders/{id}/cancel` | `{ reason, version }` | 204 |
| `POST /api/orders/{id}/clone` | — | 201 `{ "id" }` |
| `GET /api/orders/{id}/history` | — | Lista em ordem cronológica |

Não há `DELETE /api/orders/{id}`.

Filtros da listagem: `status`, `unitId`, `teamId`, `supplierId`, `eventFrom`, `eventTo` e `pendingMyApproval=true`. A busca cobre número e título. A ordem padrão é a data do evento, da mais distante no futuro para a mais antiga, com os pedidos sem data no início.

### 12.3 DTOs do pedido

```csharp
public class OrderRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Description { get; set; }
    [Required]
    public Guid? UnitId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? EventLocationId { get; set; }
    public Guid? SupplierId { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    [Range(1, 100_000)]
    public int? QuantityOfPerson { get; set; }
    public byte[]? Version { get; set; }
}
```

`OrderShort`: `id`, `number`, `title`, `status`, `eventDate`, `eventStartTime`, `unitName`, `teamName`, `supplierName`, `totalAmount`, `createdByName`, `createdAt`.

`OrderResponse`, além disso: todos os campos editáveis com os nomes relacionados, o endereço do local, `items`, `issues` (problemas que impedem a submissão), `allowedActions` e `version`.

```json
{
  "id": "0f8b2c1e-5a44-4d0b-9a3e-2c7d1b6f9a10",
  "number": "CB-2027-000042",
  "title": "Encontro de corretores de câmbio",
  "status": "Draft",
  "eventDate": "2027-01-15",
  "eventStartTime": "09:00",
  "quantityOfPerson": 20,
  "totalAmount": 528.00,
  "items": [
    {
      "id": "b1c2d3e4-0000-4000-8000-000000000001",
      "productId": "a1b2c3d4-0000-4000-8000-000000000001",
      "productName": "Pão de queijo",
      "unitOfMeasure": "Unit",
      "quantity": 60,
      "maximumQuantity": 60,
      "unitPrice": 4.50,
      "totalPrice": 270.00,
      "issue": null
    }
  ],
  "issues": [],
  "allowedActions": ["edit", "submit", "cancel", "clone"],
  "version": "AAAAAAAAB9E="
}
```

`allowedActions` serve só para a tela mostrar botões; quem autoriza é sempre a API. O exemplo mostra os enums como texto para facilitar a leitura; a API os envia como número (`Draft` = 1, `Unit` = 1).

### 12.4 Listas de seleção

Devolvem apenas id e nome (e o necessário para o pedido), no alcance de quem cria ou altera pedidos, sem exigir permissão em Unidades, Equipes ou nos cadastros.

| Rota | Devolve |
|---|---|
| `GET /api/orders/options/units` | Unidades alcançadas |
| `GET /api/orders/options/teams?unitId=` | Equipes da unidade no alcance |
| `GET /api/orders/options/event-locations?unitId=` | Locais ativos, com capacidade e endereço |
| `GET /api/orders/options/suppliers?unitId=` | Fornecedores ativos que atendem a unidade |
| `GET /api/orders/options/products?supplierId=&search=` | Produtos ativos, com preço e limite |

## 13. Mensagens de erro

| Situação | Exceção | HTTP | Mensagem |
|---|---|---|---|
| Pedido incompleto | `BusinessException` | 400 | "Informe equipe, local, fornecedor, data, hora, participantes e ao menos um item." |
| Antecedência | `BusinessException` | 400 | "A data mínima para este pedido é {data}." |
| Capacidade | `BusinessException` | 400 | "O local comporta até {n} pessoas." |
| Limite do item | `BusinessException` | 400 | "{produto}: o máximo para {p} participantes é {n}." |
| Produto inelegível | `BusinessException` | 400 | "O produto {produto} não está disponível." |
| Fornecedor inelegível | `BusinessException` | 400 | "O fornecedor não atende esta unidade." |
| Sem aprovador CECO | `BusinessException` | 400 | "A equipe não tem outro usuário que possa aprovar." |
| Sem aprovador do fornecedor | `BusinessException` | 400 | "O fornecedor não tem usuário que possa aprovar." |
| Status incompatível | `BusinessException` | 400 | "O pedido não permite esta operação no status atual." |
| Evento passado | `BusinessException` | 400 | "A data do evento já passou. Rejeite ou cancele o pedido." |
| Justificativa | `BusinessException` | 400 | "Informe a justificativa (10 a 2000 caracteres)." |
| CNPJ | `BusinessException` | 400 | "CNPJ inválido." / "Já existe um fornecedor com este CNPJ." |
| Autoaprovação | `ForbiddenException` | 403 | "Você não pode aprovar ou rejeitar um pedido que criou." |
| Sem permissão | `ForbiddenException` | 403 | "Você não tem permissão para esta operação." |
| Inexistente ou fora do alcance | `NotFoundException` | 404 | "Registro não encontrado." |
| Versão desatualizada | `ConcurrencyException` | 409 | Mensagem já existente no sistema. |

## 14. Notificações por e-mail

| Quando | Para | Assunto |
|---|---|---|
| Submissão | Aprovadores CECO possíveis (RN-22) | `[Coffee Break] {número} aguarda sua aprovação` |
| Aprovação CECO | Usuários do fornecedor que podem aprovar | `[Coffee Break] {número} aguarda aprovação do fornecedor` |
| Aprovação final | Criador | `[Coffee Break] {número} foi aprovado` |
| Rejeição | Criador | `[Coffee Break] {número} foi rejeitado` |
| Cancelamento com fornecedor já envolvido | Usuários do fornecedor | `[Coffee Break] {número} foi cancelado` |
| Cancelamento por outra pessoa | Criador | `[Coffee Break] {número} foi cancelado` |

Corpo, em texto:

```text
Pedido {número} - {título}
Evento: {data} às {hora}
Local: {nome do local}, {logradouro}, {número}, {cidade}/{UF}
Participantes: {quantidade}
Total: R$ {total}
{Justificativa: ..., quando houver}

Acesse: {endereço do sistema}/orders/{id}
```

- Usa o `IEmailSender` existente, que em Development grava no log.
- É enviado **depois** de gravada a transição. Uma falha é registrada em log e não desfaz a decisão.
- Não há reenvio automático na versão inicial: a lista `pendingMyApproval` é a fonte para quem aprova.
- O endereço do sistema vem de configuração nova.

| Chave de configuração | Padrão | Uso |
|---|---|---|
| `CoffeeBreak:AppUrl` | `https://localhost:4200` | Links dos e-mails |
| `CoffeeBreak:MinimumBusinessDays` | `3` | Antecedência mínima |
| `CoffeeBreak:TimeZone` | `America/Sao_Paulo` | Fuso dos eventos |

## 15. Telas

Todas em `Pages/authenticated`, seguindo o padrão de `/users`, com os estilos `list.css` e `form.css`, `ConfirmDialog` nas confirmações e rotas protegidas por `resourceGuard`.

| Tela | Listagem | Formulário | Ações |
|---|---|---|---|
| Marcas, Categorias | Nome, situação | Nome, descrição, ativo | Novo, editar, excluir |
| Fornecedores | Nome, CNPJ, e-mail, situação | Dados, unidades atendidas e usuários | Novo, editar, excluir |
| Locais de evento | Nome, unidade, cidade, capacidade | Endereço completo e capacidade; filtro por unidade | Novo, editar, excluir |
| Produtos | Nome, fornecedor, categoria, preço, limite | Limite somente leitura para fornecedor; filtro por fornecedor | Novo, editar, excluir |
| Feriados (Administração) | Data, nome, situação | Data, nome, ativo | Novo, editar, excluir |
| Pedidos | Número, título, evento, unidade, fornecedor, total, status | Ver abaixo | Conforme `allowedActions` |

Todas as listagens têm o botão **Atualizar**, que busca de novo a página atual, mantendo busca, filtros e ordenação. Vale também para os demais cadastros do sistema.

**Formulário do pedido**

1. Cabeçalho com número, status e o botão Voltar.
2. Problemas a corrigir, quando houver.
3. Dados do rascunho: título, descrição, unidade, equipe, local (com o endereço), fornecedor, data e hora.
4. Na mesma linha, participantes e, somente leitura, valor total, quantidade de itens (linhas do pedido) e data e hora de criação.
5. Botões, na linha do formulário: **Salvar**, **Salvar e fechar**, **Adicionar item** (só com o fornecedor salvo), **Enviar para aprovação**, **Cancelar** e **Clonar**, conforme o que for permitido. Fora do rascunho editável, os botões de decisão ficam abaixo dos itens.
6. Itens: produto, quantidade, máximo, preço, total por item e total geral, com Editar e Remover.
7. Histórico de decisões.

**Data e hora** usam máscara (`dd/mm/aaaa` e `hh:mm`) e um botão que abre o calendário ou o relógio do navegador. Valor incompleto ou inexistente impede salvar e enviar.

**Itens** são incluídos e alterados em um modal. Na inclusão, a lista mostra só o nome do produto; escolhido o produto, aparecem o preço unitário, a quantidade por pessoa e o máximo para o pedido. A recusa da API aparece dentro do modal. Remover pede confirmação.

- Depois de submetido, o formulário é somente leitura.
- Trocar fornecedor ou unidade pede confirmação quando há itens.
- Rejeitar e cancelar abrem diálogo com o campo de justificativa.
- Nos preços de rascunho, indicar "estimado".
- Junto à data, informar: "Antecedência mínima de 3 dias úteis; fins de semana e feriados cadastrados não contam."
- A tela inicial mostra ao aprovador a quantidade de pedidos aguardando sua decisão.

## 16. Implementação no projeto

### 16.1 Cadastros

Usam a cadeia existente (`...ServiceAuthorization` → `CacheDecorator` → `GenericService` → repositório), com o passo a passo do `CLAUDE.md`: entidade, configuração, `DbSet`, DTOs `Request`, `Response` e `Short`, repositório, alcance, autorização, `AddCrud`, controller, `ResourceKeys`, seed, migration e testes.

### 16.2 Alcance

- **Não** usar a regra de autoria (`CreatedInScope`) nos cadastros do módulo: os produtos criados por fornecedores sumiriam para Facilities com escopo Unidade.
- `VisibleBrands`, `VisibleCategories`: todos os não excluídos.
- `VisibleSuppliers`, `VisibleProducts`: todos; para usuário de fornecedor, só os seus.
- `VisibleEventLocations`: pelas unidades alcançadas.
- `VisibleOrders`: seção 5.4.

### 16.3 Pedidos

- Submeter, aprovar, rejeitar, cancelar, clonar e os itens não são CRUD: ficam em um serviço próprio, com autorização própria e controller próprio.
- Cada operação grava itens, totais, status e histórico em uma única transação.
- Gravações passam por `cache.Write`, para invalidar o cache.
- A autorização nunca é cacheada. Conferir que os filtros novos da listagem entram na chave do cache.
- `ListQuery` só tem um filtro por registro (`LinkedId`, `LinkedCode`); a listagem de pedidos e a de produtos precisam de um tipo de consulta com os filtros próprios.
- A conferência de aprovadores possíveis (RN-22) é uma consulta nova em `IAccessRepository`: usuários ativos da equipe ou do fornecedor com o privilégio Aprovar em `/orders`.

### 16.4 Frontend

Serviços em `Services/` (um por recurso), chamando URLs relativas `/api/...`. Rotas declaradas antes do `**`.

## 17. Testes e critérios de aceite

Testes de unidade para cálculos (quantidade, dias úteis, CNPJ, número). Testes de integração herdando `ApiTest`, com dados próprios via `Unique(...)`. O relógio deve ser substituível, para testar prazos sem depender do dia da execução.

**Feriados**
- Feriado em dia útil adia a data mínima; excluído ou inativo, deixa de adiar.
- Data repetida é recusada; sem privilégio, gravar responde 403.

**Catálogo**
- Produto sem fornecedor, marca ou categoria é recusado; preço negativo e nome vazio também.
- CNPJ inválido ou repetido é recusado, nos formatos numérico e alfanumérico.
- Usuário de fornecedor não vê nem altera dados de outro fornecedor, nem o limite por participante.
- Facilities com escopo Unidade vê produtos cadastrados pelo fornecedor.
- Usuário com unidade ou equipe não pode ser vinculado a fornecedor, e o contrário.

**Rascunho**
- Salva só com título e unidade, sem ids fictícios.
- Adicionar o mesmo produto soma a quantidade.
- O preço estimado acompanha o catálogo até a submissão.
- Trocar fornecedor remove os itens; trocar unidade limpa equipe e local.

**Submissão**
- Recusa pedido sem itens, fornecedor que não atende a unidade, local ou equipe de outra unidade, antecedência insuficiente, capacidade excedida e falta de aprovador.
- Gera número único, cópias e totais corretos; duas submissões simultâneas não duplicam.

**Aprovação**
- Recusa o próprio solicitante, usuário de outra equipe na etapa CECO, usuário de outro fornecedor e o Administrador na etapa do fornecedor.
- Recusa status inesperado, evento já passado e rejeição sem justificativa.
- O fornecedor não vê pedidos antes da aprovação CECO, nem os rejeitados ou cancelados nessa etapa.

**Cancelamento**
- Rascunho e pendências são cancelados com justificativa.
- Sem o direito de excluir, pedido aprovado não é cancelado.
- Pedido cancelado não volta a ser submetido ou aprovado.

**Clonagem**
- Cria rascunho com novo número, sem histórico, com preços atuais e itens inelegíveis sinalizados.

**Integridade e segurança**
- Mudar preço ou inativar cadastro não altera pedidos submetidos.
- Enviar `CreatedById`, `UnitPrice`, `TotalAmount` ou `Status` no corpo não tem efeito.
- Gravação sem token CSRF é recusada.
- Repetir um comando de transição não duplica o histórico.
- Falha no envio de e-mail não desfaz a transição.

## 18. Entregas

| Etapa | Conteúdo | Concluída quando |
|---|---|---|
| 1. Catálogo | Módulo no menu, marcas, categorias, fornecedores, vínculos, locais, produtos e restrições do usuário de fornecedor. | Testes de catálogo passam e as telas funcionam. |
| 2. Pedidos | Ação Aprovar, rascunho, itens, limites, totais, listas de seleção, alcance, submissão e clonagem. | Testes de rascunho, submissão e clonagem passam. |
| 3. Aprovações | CECO, fornecedor, rejeição, cancelamento, histórico e e-mails. | Todos os testes passam, inclusive os anteriores. |

A ação Aprovar entra na etapa 2 porque a submissão precisa dela para conferir a RN-22.

## 19. Orientações para quem implementar

1. Este documento é a base proposta, não uma política corporativa confirmada.
2. Conflito entre o documento e o código, o banco ou uma orientação posterior deve ser informado, não resolvido em silêncio.
3. Não inventar serviços, credenciais, permissões ou dependências.
4. Autorização e invariantes ficam no backend.
5. Relatar apenas os testes realmente executados.
6. Não executar migration destrutiva sem plano aprovado.

## 20. Decisões a confirmar

| # | Decisão assumida | Onde |
|---|---|---|
| 1 | Só Facilities cria pedidos, por unidade ou para todas. | 5.3 |
| 2 | CECO é a aprovação por alguém da equipe do pedido (e não por centro de custo). | RN-18 |
| 3 | O Administrador e o Facilities decidem as duas etapas, inclusive no próprio pedido. | RN-20, RN-21 |
| 4 | Só Facilities define o limite por participante. | RN-28 |
| 5 | Sem aprovador possível, a submissão é bloqueada. | RN-22 |
| 6 | Só o Administrador e o Facilities cancelam pedido aprovado. | RN-26 |
| 7 | Depois do início do evento, só o Administrador e o Facilities aprovam, na etapa do fornecedor. | RN-16 |
| 8 | Feriados de cadastro único (sem distinção por estado ou cidade) e fuso único. | 10.2 |
| 9 | Fornecedores e produtos são visíveis a todas as unidades. | RN-32 |
| 10 | Basta um aprovador por etapa, sem valor limite de alçada. | 11.4 |

## 21. Histórico do documento

| Versão | Mudança |
|---|---|
| Inicial | Objetivo, entidades e classes. |
| 4.0 | Regras de negócio, validações, fluxos e critérios de aceite. |
| 5.0 | Alinhamento ao sistema: perfis e privilégios, endereço no local de evento, fornecedor no sistema, sem migração de dados, contradições resolvidas. |
| 5.1 | Detalhamento: glossário, diagramas, classes, tabelas, alcance por operação, API e DTOs, listas de seleção, mensagens, e-mails, telas, cálculos com exemplos e testes. |
| 5.2 | Cadastro de feriados no cálculo da antecedência; botão Atualizar nas listagens; formulário do pedido com totais, máscara de data e hora, modais de item e botões reunidos; script de dados de exemplo. |
