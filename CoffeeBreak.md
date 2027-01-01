# Coffee Break | Especificação funcional e técnica

**Versão:** 6.4 (uma imagem por produto) · 01/01/2027  
**Estado:** implementada (as decisões assumidas seguem abertas à revisão)  
**Origem:** versão inicial do `CoffeeBreak.md` (intenção e entidades), versão 4.0 (regras e validações), o pedido de mudanças de 29/12/2026 (`20261229-02.md`) e o código do repositório.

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
22. [Guia rápido: quem pode fazer o quê](#22-guia-rápido-quem-pode-fazer-o-quê)
23. [Implantação da versão 6.0](#23-implantação-da-versão-60)
24. [Limitações conhecidas](#24-limitações-conhecidas)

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
5. Submissão, aprovação CECO, aprovação do fornecedor, confirmação de recebimento, rejeição, cancelamento (manual e automático) e clonagem.
6. Listagem, filtros e histórico de decisões.
7. Inativação de cadastros, sem apagar o histórico.
8. Avisos por e-mail nas mudanças de status.
9. PDF do pedido, com o histórico de aprovação, depois do rascunho.

### 1.2 Fora do escopo

Pagamento, notas fiscais, estoque, acompanhamento de entrega em tempo real, integração com ERP, reserva de salas, orçamento por centro de custo, cupons, descontos, impostos, frete, múltiplas moedas, anexos e compra automática.

## 2. Glossário

| Termo | Significado neste documento |
|---|---|
| Facilities | Equipe que organiza os eventos, faz os pedidos e **administra o módulo**. É também o nome do perfil de fábrica. |
| CECO | Primeira aprovação, interna, feita pela equipe do pedido (RN-18). |
| Fornecedor | Empresa que vende os produtos. |
| Usuário de fornecedor | Usuário do sistema vinculado a um fornecedor em `Approver`. Tratado como externo. |
| Local de evento | Endereço onde o pedido é entregue. |
| Rascunho | Pedido ainda não submetido, editável. |
| Pedido pendente | Pedido aguardando CECO ou fornecedor. |
| Recebimento | Confirmação de que a entrega foi feita. Encerra o pedido. |
| Administrar o módulo | Poder decidir as duas etapas e cancelar até antes do recebimento. Vale para o Administrador (todo o sistema) e o Facilities (só o Coffee Break). |
| Em nome do fornecedor | Decisão da etapa do fornecedor tomada pelo Administrador ou pelo Facilities. |
| Sistema | Autor das ações automáticas no histórico. |
| Alcance | Conjunto de registros que o escopo de um privilégio permite ver ou alterar. |

## 3. Atores

| Ator | Perfil | O que faz | Interno |
|---|---|---|---|
| Facilities | `Facilities` (de fábrica) | Mantém os cadastros, cria, submete, clona e recebe pedidos; decide as duas etapas, inclusive nos próprios; cancela até antes do recebimento. | Sim |
| Aprovador CECO | `CECO` (seed) | Consulta, aprova ou rejeita pedidos das suas equipes. | Sim |
| Fornecedor | `Fornecedor` (seed) | Mantém seus produtos; consulta, aprova ou rejeita pedidos do seu fornecedor. | Não |
| Recebimento | `CB Recebimento` (de fábrica) | Vê os pedidos aprovados e recebidos de todas as unidades e confirma a entrega. | Sim |
| Administrador | `Administrador` | Cria usuários, perfis e permissões; acesso total ao sistema, inclusive tudo o que o Facilities faz. | Sim |
| Sistema | — | Cancela os pedidos sem aprovação CECO a menos de 24 horas do evento. | — |

Um usuário interno pode acumular perfis, e os direitos se somam. Um usuário de fornecedor não pode ter os perfis Administrador, Usuário, Facilities ou CB Recebimento.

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
| RN-24 | Rejeição e cancelamento exigem justificativa, de 10 a 255 caracteres. Ambos são definitivos. Na aprovação ela é opcional (até 255), salvo no lugar do fornecedor (RN-21). |
| RN-25 | Rascunhos e pedidos pendentes são cancelados por quem os criou, pelo Administrador ou pelo Facilities. |
| RN-26 | **DA.** Pedido aprovado só é cancelado pelo Administrador ou pelo Facilities. Pedido recebido ou rejeitado não é cancelado. |
| RN-27 | Cancelar um pedido aprovado não garante que o fornecedor cancelou o serviço: o sistema avisa o fornecedor por e-mail, e a confirmação é tratada fora do sistema. |

### 4.3.1 Recebimento e cancelamento automático

| ID | Regra |
|---|---|
| RN-35 | O **recebimento** confirma a entrega física de um pedido aprovado, que passa a **Recebido**, estado final. Exige o direito de **Receber** pedidos, que o Administrador, o Facilities e o perfil CB Recebimento têm, em qualquer unidade ou equipe. |
| RN-36 | O recebimento só é confirmado a partir da data do evento, com observação opcional, e quem criou o pedido é avisado por e-mail. Usuário de fornecedor não recebe. |
| RN-37 | Quem tem o direito de Receber enxerga os pedidos aprovados e recebidos de todas as unidades. |
| RN-38 | Pedido **aguardando CECO** a menos de 24 horas (corridas) do evento é cancelado pelo sistema, com a justificativa no histórico e o autor "Sistema". Quem criou e os aprovadores CECO são avisados. A verificação roda ao subir a API e a cada 15 minutos, e a aprovação CECO é recusada dentro desse prazo. |

### 4.4 Cadastros e acesso

| ID | Regra |
|---|---|
| RN-28 | **DA.** Só Facilities define o limite por participante (`QuantityPerPerson`). O produto criado pelo fornecedor começa com limite 1, e o fornecedor não o altera. |
| RN-29 | O usuário de fornecedor só vê e altera dados do próprio fornecedor. **DA.** O cadastro do fornecedor (inclusive o dele), as marcas e as categorias são mantidos só por usuários internos (Facilities): o fornecedor não cria, altera nem exclui, mesmo que o perfil dê o privilégio. |
| RN-30 | Cadastros usados em pedidos não são excluídos, apenas inativados. Inativar não altera pedidos nem os valores já copiados. |
| RN-31 | Cada mudança de status é registrada no histórico, com autor e instante do servidor, na mesma transação. |
| RN-32 | **DA.** Marcas, categorias, fornecedores e produtos são **catálogos globais**: todo usuário interno com permissão vê todos, qualquer que seja o escopo. |
| RN-33 | **DA.** Locais de evento e vínculos fornecedor–unidade seguem o alcance por unidade: só se altera o que pertence a uma unidade alcançada. |
| RN-34 | **DA.** Inativar fornecedor ou produto depois da submissão não impede a aprovação do pedido; Facilities pode cancelá-lo. |

## 5. Perfis, permissões e alcance

Um **perfil** recebe **privilégios** (recurso × ação × escopo), e o Administrador tem acesso total sem consultá-los. Os perfis `CECO` e `Fornecedor` vêm no seed com suas permissões, mas são perfis comuns: podem ser alterados nas telas de perfis e de permissões, e nenhuma regra depende do nome ou do Id deles.

Dois perfis são **de fábrica**, identificados pelo Id (nunca pelo nome), porque as regras dependem deles:

| Perfil | Id | Privilégios do seed |
|---|---|---|
| `Facilities` | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a03` | Todo o módulo com escopo **Todos** (ver 5.3) |
| `CB Recebimento` | `7a1f0c52-3b9d-4e6a-8c41-2d5e9b7f1a04` | Pedidos: Listar, Consultar e Receber, com escopo Próprio |

- Os dois podem ser renomeados, mas **não excluídos** ("Este perfil é usado pelas regras do Coffee Break e não pode ser excluído.").
- São de sistema (`IsSystem`): só o Administrador os altera.
- Ninguém os concede sem ter todos os privilégios deles (regra geral contra escalada).
- O poder de "administrar o módulo" vem de **ter o perfil** Facilities (ativo), e não dos privilégios: retirar um privilégio dele na tela de permissões ainda tira o acesso à operação correspondente.

### 5.1 Ações novas: Aprovar e Receber

Além de Listar (1), Consultar (2), Criar (3), Alterar (4) e Excluir (5), o módulo acrescenta:

| Id | Ação | Nome na tela | Uso |
|---|---|---|---|
| 6 | `Approve` | Aprovar | `POST /api/orders/{id}/approve` e `/reject` |
| 7 | `Receive` | Receber | `POST /api/orders/{id}/receive` |

As duas só têm efeito em `/orders`, e a grade de permissões só as libera nesse recurso. Ter o direito de Receber, com qualquer escopo, faz o usuário enxergar os pedidos aprovados e recebidos de todas as unidades (5.4).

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

### 5.3 Matriz de permissões

L = Listar, R = Consultar, C = Criar, U = Alterar, D = Excluir, A = Aprovar, Rc = Receber. Entre parênteses, o escopo. Os quatro perfis vêm do seed com estas permissões; as de CECO e Fornecedor podem ser ajustadas nas telas.

| Recurso | Facilities | Recebimento | Aprovador CECO | Fornecedor |
|---|---|---|---|---|
| Pedidos | L R C U D A Rc (Todos) | L R Rc (Próprio) | L R A (Equipe) | L R A (Próprio) |
| Produtos | L R C U D (Todos) | — | L R | L R C U (Próprio) |
| Fornecedores | L R C U D (Todos) | — | — | L R (Próprio) |
| Locais de evento | L R C U D (Todos) | — | L R (Equipe) | — |
| Marcas | L R C U D (Todos) | — | L R | L R |
| Categorias | L R C U D (Todos) | — | L R | L R |
| Vínculos fornecedor–unidade | L R C U D (Todos) | — | — | — |
| Usuários do fornecedor | L R C D (Todos) | — | — | — |
| Feriados (Administração) | L R C U D (Todos) | — | — | — |

- O CECO precisa de escopo **Equipe** ou maior em Aprovar: com escopo Próprio não alcança pedidos de outras pessoas, e não conta como aprovador na submissão.
- Para o usuário de fornecedor, o escopo gravado não amplia o alcance: o vínculo em `Approver` sempre limita (RN-29).
- Facilities **não precisa** de permissão em Unidades, Equipes ou Usuários: as listas de seleção vêm de rotas próprias do módulo ([seção 12.4](#124-listas-de-seleção)). O seed também lhe dá os Feriados (ações 1 a 5, escopo Todos), mas não os vínculos de perfil, que continuam com o Administrador.
- **DA.** Inicialmente só Facilities cria pedidos. Para liberar outras pessoas, basta dar o privilégio ao perfil delas.
- O Administrador cria os usuários (inclusive os de fornecedores) e atribui os perfis; Facilities vincula os usuários ao fornecedor.

### 5.4 Alcance dos pedidos

Pedidos **não** seguem a regra de autoria dos cadastros. O alcance é definido em `ScopeQueries`, pela equipe e unidade do pedido:

| Situação | Pedidos visíveis |
|---|---|
| Escopo Próprio | Os que o usuário criou |
| Escopo Equipe | Os próprios e os das suas equipes |
| Escopo Unidade | Os anteriores e os das suas unidades |
| Escopo Todos | Todos |
| Quem tem o direito de **Receber** | Além do que o escopo permite, todos os **Aprovados** e **Recebidos** |
| Usuário de fornecedor | Somente os do seu fornecedor **que já passaram pela aprovação CECO** (há um `ApproveCeco` no histórico) |

Consulta fora do alcance responde 404; alteração fora do alcance, 403 (404 para o Administrador), como no restante do sistema.

Unidades, equipes e locais que o usuário pode colocar em um pedido:

| Escopo do privilégio Criar | Unidades | Equipes |
|---|---|---|
| Equipe | As unidades das suas equipes | Só as suas equipes |
| Unidade | As suas unidades | Todas das suas unidades e as suas |
| Todos | Todas | Todas |

Criar pedido aceita qualquer escopo. O escopo **Próprio** não indica unidade, por isso vale como **Equipe**: quem tem o direito de Criar cria e clona nas próprias equipes.

### 5.5 Autorização por operação

| Operação | Privilégio em `/orders` | Condições adicionais |
|---|---|---|
| Listar, consultar, histórico | List / Read | Alcance (5.4) |
| Baixar o PDF | Read | Alcance (5.4); status diferente de `Draft` |
| Criar e clonar | Create | Usuário interno; unidade e equipe no alcance; clonar exige também Read na origem |
| Editar rascunho e itens | Update | Usuário interno, status `Draft`, alcance |
| Submeter | Update | Usuário interno, status `Draft`, alcance |
| Aprovar ou rejeitar (CECO) | Approve | RN-18, RN-20, RN-21, RN-38 |
| Aprovar ou rejeitar (fornecedor) | Approve | RN-16, RN-19, RN-20, RN-21 |
| Cancelar rascunho ou pendente | Read | Ser o criador, ou administrar o módulo (RN-25) |
| Cancelar aprovado | Read | Administrar o módulo (RN-26) |
| Confirmar recebimento | Receive | Usuário interno, status `Approved`, a partir da data do evento (RN-35, RN-36) |

O cancelamento não usa mais os direitos de Alterar ou Excluir.

`allowedActions`, na resposta do pedido, diz quais botões mostrar:

| Valor | Quando aparece |
|---|---|
| `edit`, `submit` | Rascunho que o usuário pode alterar |
| `approve`, `reject` | Pendente que o usuário pode decidir |
| `onBehalf` | Junto de `approve`, quando a decisão será em nome do fornecedor (a tela pede justificativa) |
| `receive` | Aprovado, no dia do evento ou depois, para quem tem o direito de Receber |
| `cancel` | Conforme RN-25 e RN-26 |
| `clone` | Usuário interno com o direito de Criar e a unidade do pedido ao alcance |

A listagem (`GET /api/orders`) também devolve `allowedActions` em cada item, só com `edit`, `submit` e `cancel`, pelas mesmas regras. A tela mostra o **Cancelar** da linha apenas no rascunho e nos pendentes: o pedido aprovado é cancelado de dentro dele.

### 5.6 Usuário de fornecedor

Um usuário é de fornecedor quando existe ao menos um registro dele em `Approver`. As regras abaixo alteram cadastros **já existentes** no sistema:

| Onde | Regra |
|---|---|
| Vincular ao fornecedor | Recusar usuário com unidade, equipe ou um dos perfis internos (`ProtectedAccounts.InternalRoleIds`: Administrador, Usuário, Facilities e CB Recebimento). |
| `UserUnitRepository`, `UserTeamRepository` | Recusar vínculo para usuário de fornecedor. |
| `UserRoleRepository` | Recusar os mesmos quatro perfis para usuário de fornecedor. |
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
    public Guid? ActorUserId { get; set; }          // nulo: ação automática (Sistema)
    public User? ActorUser { get; set; }
    public string? Reason { get; set; }
    public bool OnBehalfOfSupplier { get; set; }
    public DateTime OccurredAt { get; set; }
}

public enum ApprovalAction { Submit = 1, ApproveCeco = 2, ApproveSupplier = 3, Reject = 4, Cancel = 5, Receive = 6 }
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

**Imagem (DA).** Cada produto tem no máximo uma, opcional, na tabela `ProductImages`, separada para as listagens não carregarem os bytes e para a troca não mudar a versão do produto.

- Aceita JPEG, PNG ou WebP, conferidos pelo conteúdo (não pelo nome nem pelo tipo informado), com até 2 MB. SVG não é aceito, porque pode conter script.
- O navegador reduz a imagem ao lado maior de 800 px antes de enviar, o que também descarta os metadados da foto. A redução é conveniência: a API aceita qualquer imagem válida dentro do limite.
- Ver exige consultar o produto, e enviar ou remover exigem alterá-lo, sempre com o produto ao alcance. No pedido, vale a mesma regra das listas de seleção.
- A remoção apaga o registro. Não há histórico de imagens.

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
- `OccurredAt` em UTC, do servidor.
- `ActorUserId` nulo indica ação automática; a API devolve o autor como "Sistema".
- `OnBehalfOfSupplier` é verdadeiro quando quem decidiu a etapa do fornecedor não é vinculado a ele.

| Ação | Na tela | `Reason` |
|---|---|---|
| `Submit` | Submissão | Vazio |
| `ApproveCeco` | Aprovação CECO | Justificativa opcional (até 255) |
| `ApproveSupplier` | Aprovação do fornecedor | Opcional (até 255); obrigatória em nome do fornecedor (10 a 255) |
| `Reject` | Rejeição | Obrigatório (10 a 255) |
| `Cancel` | Cancelamento | Obrigatório (10 a 255); no automático, o texto do sistema |
| `Receive` | Recebimento | Observação opcional (até 255) |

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
| `ProductImages` | `ProductId` | Um para um com `Products`, apagada junto |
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

A migration `ImportacaoDeProdutos` inclui a tabela `ProductImports`, da exportação e importação de produtos em CSV: veja o [product-Idempotency-key.md](product-Idempotency-key.md).

A migration `FluxoRecebimento` (`20261230033419`) torna `ActorUserId` opcional, inclui `OnBehalfOfSupplier`, a ação Receber, os dois perfis de fábrica e seus 44 privilégios. Se já existir um perfil criado à mão chamado `Facilities` ou `CB Recebimento`, ele é excluído logicamente e seus usuários, e os privilégios que o novo perfil não tiver, passam para o de fábrica.

A migration `Feriados`, anterior, inclui a tabela `Holidays` e o recurso `/holidays` (`524500000026`, módulo Administração). Nenhum feriado vem no seed.

A migration `ProdutosDeExemplo` (`20261230170000`) insere os fornecedores **Fornecedor de Teste 01** e **02**, ligados à unidade do seed, com 28 produtos cada, além das marcas e categorias usadas. Só grava o que ainda não existe, e roda **em todos os ambientes, inclusive produção**. Os usuários dos fornecedores não são criados: sem vinculá-los, os pedidos desses fornecedores não podem ser enviados. Desfazê-la remove só os 40 produtos acrescentados que nenhum pedido usa.

A migration `ImagemDoProduto` (`20270101050357`) cria a tabela `ProductImages`.

**Dados de exemplo (desenvolvimento).** `Back/04-Data/CoffeeBreak.Persistence/Scripts/seed-exemplo.sql` preenche as tabelas do módulo que estiverem vazias. Não faz parte das migrations; os pedidos dependem dos usuários de teste descritos no cabeçalho do script.

**Imagens de exemplo (desenvolvimento).** `Back/04-Data/CoffeeBreak.Persistence/Scripts/seed-imagens.sql` grava as imagens dos produtos que ainda não têm, ligando-as pelo CNPJ do fornecedor e pelo nome do produto. Autores e licenças estão em `seed-imagens-creditos.md`, na mesma pasta.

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

Se um pedido pendente ficar sem aprovador (usuário inativado ou removido da equipe), ele permanece no status; a tela informa a falta, e o Administrador ou o Facilities podem decidir ou cancelar. Sem decisão CECO, o prazo da RN-38 acaba cancelando o pedido.

### 9.1 Status × ação × quem

"Gestor" é o Administrador ou o Facilities.

| Status | Editar e submeter | Aprovar | Rejeitar | Cancelar | Receber | Clonar |
|---|---|---|---|---|---|---|
| Rascunho | Quem pode alterar | — | — | Criador ou gestor | — | Sim |
| Aguardando CECO | — | Equipe do pedido ou gestor, até 24 h antes | Equipe do pedido ou gestor | Criador ou gestor | — | Sim |
| Aguardando fornecedor | — | Fornecedor (até o início do evento) ou gestor | Fornecedor ou gestor | Criador ou gestor | — | Sim |
| Aprovado | — | — | — | Gestor | Direito de Receber, do dia do evento em diante | Sim |
| Rejeitado, Recebido, Cancelado | — | — | — | — | — | Sim |

"Clonar" exige ser interno e poder criar pedidos. Em "Aprovar" e "Rejeitar", o criador só decide o próprio pedido se for gestor.

### 9.2 Cancelamento automático

- Alvo: pedidos **Aguardando CECO** cuja data e hora do evento estejam a menos de 24 horas (ou já tenham passado), no fuso dos eventos. São horas corridas: fins de semana e feriados contam.
- Quem executa: o serviço de fundo `ExpiredOrdersCancellation`, ao subir a API e a cada 15 minutos.
- Efeito: status `Cancelled`, `CancelledById` nulo, e registro no histórico com autor "Sistema" e a mensagem: "Cancelado automaticamente: faltavam menos de 24 horas para o evento e o pedido não havia recebido a aprovação CECO."
- Aviso por e-mail ao criador e aos aprovadores CECO possíveis. O fornecedor não é avisado, pois o pedido não chegou a ele.
- A aprovação CECO é recusada dentro do prazo mesmo que o serviço ainda não tenha rodado.
- Se alguém decidir o pedido no mesmo instante, a gravação do serviço é descartada e conferida de novo na próxima volta.
- **Não** são afetados: rascunhos, pedidos aguardando o fornecedor e aprovados.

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

| Prazo | Como conta | Efeito |
|---|---|---|
| Antecedência na submissão | 3 dias úteis completos | Submissão recusada |
| Aprovação CECO | 24 horas corridas antes da data e hora do evento | Aprovação recusada e pedido cancelado |
| Aprovação do fornecedor | Até a data e hora do evento | Depois disso, só o gestor aprova |
| Recebimento | A partir do **dia** do evento (a hora não conta) | Antes disso é recusado |

```csharp
public static DateOnly EarliestEventDate(DateOnly submission, int businessDays, IReadOnlySet<DateOnly>? holidays = null)
{
    var date = submission;
    var counted = 0;
    while (counted < businessDays)
    {
        date = date.AddDays(1);
        if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && holidays?.Contains(date) != true)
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

1. Os aprovadores CECO da equipe recebem um e-mail, consultam o pedido e aprovam ou rejeitam; ao aprovar, podem registrar uma justificativa.
2. Aprovado, os usuários do fornecedor com direito de aprovar recebem o e-mail e decidem.
3. Quem criou o pedido é avisado da aprovação final ou da rejeição.
4. O Administrador ou o Facilities podem decidir qualquer etapa. Na do fornecedor, a aprovação pede justificativa e o histórico marca "em nome do fornecedor".

Basta a decisão de **um** aprovador por etapa. Não há limite de alçada por valor.

### 11.5 Cancelamento

1. Quem tem o direito informa a justificativa.
2. O servidor confere status, permissão e versão e grava o cancelamento e o histórico.
3. Se o pedido estava aguardando o fornecedor ou aprovado, os usuários do fornecedor são avisados (RN-27).
4. Se quem cancelou não é o criador, o criador é avisado.
5. Os aprovadores CECO só são avisados no cancelamento automático.

### 11.5.1 Recebimento

1. No dia do evento ou depois, quem tem o direito de Receber abre o pedido aprovado.
2. Aciona **Confirmar recebimento**, com observação opcional.
3. O pedido passa a **Recebido**, o histórico registra quem e quando, e o criador é avisado.

Não há recusa de entrega nem recebimento parcial: problemas na entrega são tratados fora do sistema.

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
| `/api/products/{id}/image` | consultar, enviar (`PUT`, multipart com o campo `file`) e remover | — | — |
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
| `POST /api/orders/{id}/approve` | `{ reason?, version }` | 204; a etapa vem do status atual; `reason` é opcional, mas obrigatório no lugar do fornecedor |
| `POST /api/orders/{id}/receive` | `{ reason?, version }` | 204; `reason` é a observação |
| `POST /api/orders/{id}/reject` | `{ reason, version }` | 204 |
| `POST /api/orders/{id}/cancel` | `{ reason, version }` | 204 |
| `POST /api/orders/{id}/clone` | — | 201 `{ "id" }` |
| `GET /api/orders/{id}/pdf` | — | Arquivo `<número>.pdf`; 400 no rascunho, 404 fora do alcance (12.2.1) |
| `GET /api/orders/{id}/history` | — | Lista em ordem cronológica: `action`, `fromStatus`, `toStatus`, `actorName`, `reason`, `onBehalfOfSupplier`, `occurredAt` |

Não há `DELETE /api/orders/{id}`.

Filtros da listagem: `status`, `unitId`, `teamId`, `supplierId`, `eventFrom`, `eventTo` e `pendingMyApproval=true`. A busca cobre número e título. `sort` aceita os campos de `OrderShort`; a tela usa `number`, `title`, `eventDate`, `unitName`, `supplierName`, `itemCount`, `totalAmount`, `status` (pelo número do status), `createdByName` e `requestedAt`.

`pendingMyApproval=true` traz: na etapa CECO, os pedidos das equipes do usuário criados por outras pessoas (para o gestor, todos, inclusive os próprios); na etapa do fornecedor, os do fornecedor do usuário. As aprovações em nome do fornecedor não entram, por serem exceção. A ordem padrão é a data do evento, da mais distante no futuro para a mais antiga, com os pedidos sem data no início.

#### 12.2.1 PDF do pedido

Gerado na hora por `OrderPdfDocument` (PDFsharp/MigraDoc 6.2.4), em A4:

- Cabeçalho com o logo, "Coffee Break" e a etiqueta do status, nas cores da tela (15.2).
- Número e data de criação; unidade e local com endereço; equipe e fornecedor; data e horário do evento.
- Itens numerados com dois dígitos, em ordem de nome do produto: descrição (o nome), preço unitário, quantidade, total e total geral.
- Em página própria, o **histórico de aprovação** em ordem cronológica: data e hora, ação (com "em nome do fornecedor", se for o caso), responsável e justificativa.
- Rodapé com página, número do pedido e data de emissão.

Valores e datas saem em `pt-BR`, no fuso `CoffeeBreak:TimeZone`. O logo vai embutido no assembly; a fonte é a **Consolas instalada no Windows**.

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

`OrderShort`: `id`, `number`, `title`, `status`, `eventDate`, `eventStartTime`, `unitName`, `teamName`, `supplierName`, `itemCount` (linhas de produto, não a soma das quantidades), `totalAmount`, `createdByName`, `createdAt`, `requestedAt` (a criação, no rascunho; depois, o envio; o cancelado sem envio mantém a criação), `version` (para enviar ou cancelar direto da listagem) e `allowedActions` (seção 5.5).

`OrderResponse`, além disso: todos os campos editáveis com os nomes relacionados, o endereço do local, `items`, `issues` (problemas que impedem a submissão ou, no pendente, a aprovação), `allowedActions` e `version`.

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

`allowedActions` (valores na [seção 5.5](#55-autorização-por-operação)) serve só para a tela mostrar botões; quem autoriza é sempre a API. O exemplo mostra os enums como texto para facilitar a leitura; a API os envia como número (`Draft` = 1, `Unit` = 1).

### 12.4 Listas de seleção

Devolvem apenas id e nome (e o necessário para o pedido), no alcance de quem cria ou altera pedidos, sem exigir permissão em Unidades, Equipes ou nos cadastros.

| Rota | Devolve |
|---|---|
| `GET /api/orders/options/units` | Unidades alcançadas |
| `GET /api/orders/options/teams?unitId=` | Equipes da unidade no alcance |
| `GET /api/orders/options/event-locations?unitId=` | Locais ativos, com capacidade e endereço |
| `GET /api/orders/options/suppliers?unitId=` | Fornecedores ativos que atendem a unidade |
| `GET /api/orders/options/products?supplierId=&search=` | Produtos ativos, com preço, limite e `imageVersion` |
| `GET /api/orders/options/products/{id}/image` | Imagem do produto para quem cria pedidos |
| `GET /api/products/options/suppliers`, `/brands`, `/categories` | Listas da tela de produtos; bastam a permissão de listar produtos. O usuário de fornecedor recebe só o próprio fornecedor |

## 13. Mensagens de erro

| Situação | Exceção | HTTP | Mensagem |
|---|---|---|---|
| Pedido incompleto | `BusinessException` | 400 | "Informe {campos que faltam}." (equipe, local, fornecedor, data, hora, participantes, ao menos um item) |
| Antecedência | `BusinessException` | 400 | "A data mínima para este pedido é {data}." |
| Capacidade | `BusinessException` | 400 | "O local comporta até {n} pessoas." |
| Local ou equipe inelegível | `BusinessException` | 400 | "O local não está disponível." / "A equipe não está disponível." / "A equipe não pertence à unidade do pedido." |
| Item sem fornecedor | `BusinessException` | 400 | "Escolha o fornecedor antes de adicionar produtos." |
| Limite do item | `BusinessException` | 400 | "{produto}: o máximo para {p} participantes é {n}." / "Quantidade acima do permitido." (mais de 100000) |
| Produto inelegível | `BusinessException` | 400 | "O produto {produto} não está disponível." |
| Fornecedor inelegível | `BusinessException` | 400 | "O fornecedor não atende esta unidade ou está inativo." |
| Sem aprovador CECO | `BusinessException` | 400 | "A equipe não tem outro usuário que possa aprovar." |
| Sem aprovador do fornecedor | `BusinessException` | 400 | "O fornecedor não tem usuário que possa aprovar." |
| Status incompatível | `BusinessException` | 400 | "O pedido não permite esta operação no status atual." |
| Prazo CECO | `BusinessException` | 400 | "Faltam menos de 24 horas para o evento: o pedido não pode mais receber a aprovação CECO." |
| Evento passado (fornecedor) | `BusinessException` | 400 | "A data do evento já passou. Rejeite ou cancele o pedido." |
| Recebimento cedo demais | `BusinessException` | 400 | "O recebimento só pode ser confirmado a partir da data do evento." |
| Justificativa | `BusinessException` | 400 | "Informe a justificativa (10 a 255 caracteres)." |
| Perfil de fábrica | `BusinessException` | 400 | "Este perfil é usado pelas regras do Coffee Break e não pode ser excluído." |
| CNPJ | `BusinessException` | 400 | "CNPJ inválido." / "Já existe um fornecedor com este CNPJ." |
| Autoaprovação | `ForbiddenException` | 403 | "Você não pode aprovar ou rejeitar um pedido que criou." |
| Sem permissão | `ForbiddenException` | 403 | "Você não tem permissão para esta operação." |
| Inexistente ou fora do alcance | `NotFoundException` | 404 | "Registro não encontrado." |
| Versão desatualizada | `ConcurrencyException` | 409 | Mensagem já existente no sistema. |

Avisos em `issues` de um pedido pendente: "Faltam menos de 24 horas para o evento: o pedido será cancelado automaticamente.", "A data do evento já passou. Só o Administrador ou o Facilities ainda podem aprovar." e "Não há usuário disponível para aprovar esta etapa."

## 14. Notificações por e-mail

| Quando | Para | Assunto |
|---|---|---|
| Submissão | Aprovadores CECO possíveis (RN-22) | `[Coffee Break] {número} aguarda sua aprovação` |
| Aprovação CECO | Usuários do fornecedor que podem aprovar | `[Coffee Break] {número} aguarda aprovação do fornecedor` |
| Aprovação final | Criador | `[Coffee Break] {número} foi aprovado` |
| Rejeição | Criador | `[Coffee Break] {número} foi rejeitado` |
| Cancelamento com fornecedor já envolvido | Usuários do fornecedor | `[Coffee Break] {número} foi cancelado` |
| Cancelamento por outra pessoa | Criador | `[Coffee Break] {número} foi cancelado` |
| Cancelamento automático | Criador e aprovadores CECO possíveis | `[Coffee Break] {número} foi cancelado automaticamente` |
| Recebimento | Criador | `[Coffee Break] {número} foi recebido` |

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

- "Aprovadores possíveis" são usuários ativos, com o direito de Aprovar, da equipe (ou do fornecedor) do pedido, sem contar o criador, o Administrador e o Facilities. Quem é gestor não recebe os pedidos de aprovação por e-mail.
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

Todas em `Pages/authenticated`, com os estilos `list.css`, `form.css` e `src/tabela.css`, `ConfirmDialog` nas confirmações e rotas protegidas por `resourceGuard`.

| Tela | Listagem | Formulário | Ações |
|---|---|---|---|
| Marcas, Categorias | Nome, descrição, situação | Nome, descrição, ativo | Novo, editar, excluir |
| Fornecedores | Nome, CNPJ, e-mail, situação | Dados, unidades atendidas, usuários e produtos | Novo, editar, excluir (também dentro da edição) |
| Locais de evento | Nome, unidade, cidade, UF, capacidade | Endereço completo e capacidade; filtro por unidade | Novo, editar, excluir |
| Produtos | Nome, fornecedor, categoria, preço, limite | Limite somente leitura para fornecedor; filtros por fornecedor, categoria e marca; listas de fornecedor, marca e categoria pelas rotas da própria tela (12.4); imagem ao lado do formulário na edição, gravada assim que é escolhida | Novo, editar, excluir |
| Feriados (Administração) | Data, nome, situação | Data, nome, ativo | Novo, editar, excluir |
| Pedidos | Número, título, evento, unidade, fornecedor, itens, total, status, criado por, criado/enviado em | Ver 15.2 | Conforme o status e `allowedActions` |

### 15.1 Comportamentos comuns

- **Menu lateral.** Logo, **Início** e um grupo por módulo, com ícones. Um módulo aberto por vez (o da tela atual ou, sem ele, o primeiro), com o módulo e a tela atuais em destaque. O logo do café recolhe e expande o menu; recolhido, escolher o ícone de um módulo também o expande. No rodapé ficam o nome do usuário, com um avatar das iniciais (só o avatar, com o menu recolhido), o botão **Tema claro/Tema escuro**, **Trocar senha** e **Sair**. Sem escolha, o tema segue o do sistema; a escolha fica guardada no navegador e vale também nas telas de login. Não há barra superior. Em tela estreita começa recolhido e, aberto, passa por cima do conteúdo.
- **Endereço próprio.** `/x` é a listagem, `/x/new` o cadastro novo e `/x/:id` a edição. Vale para os pedidos (`/orders/:id` é o link dos e-mails). Exceção: os produtos dentro do fornecedor não mudam o endereço.
- **Listagens.** As ações da linha ficam na primeira coluna, como ícones, com o nome ao passar o mouse. As situações aparecem como etiquetas com um ponto colorido, e os nomes de pessoas com as iniciais. Em tela estreita, cada linha vira um cartão (menos os itens do pedido e a grade de privilégios).
- **Cores.** Os temas claro e escuro usam uma paleta só, definida em `src/styles.css`; o visual das tabelas, em `src/tabela.css`, é adaptado do Data Table do PowerApps UI (licença MIT).
- O título de cada tela tem à esquerda o mesmo ícone do menu.
- Todo formulário tem **Voltar** à direita do título. No fornecedor com abas, o topo já tem **Voltar para fornecedores**.
- **Salvar** mantém na tela; **Salvar e fechar**, no menu ao lado (▼), volta à listagem.
- Confirmações de sucesso aparecem em um **Snackbar** no canto superior direito, por 4 segundos; erros ficam na tela.
- Toda listagem tem **Atualizar**, que busca de novo mantendo página, busca, filtros e ordenação.
- No campo **Preço**, o ponto digitado vira vírgula; são aceitas até duas casas decimais.

### 15.2 Pedidos

**Listagem.** Busca por número ou título, filtro por status, "Aguardando minha aprovação" e ordenação clicando no título das dez colunas (▲▼). Ações de cada linha, conforme a permissão e as regras do pedido: no rascunho, editar, enviar para aprovação e cancelar (quem não pode editar vê abrir); aguardando CECO ou fornecedor, abrir e cancelar; nos demais status, só abrir. As duas últimas colunas são quem criou o pedido e a data: a da criação, no rascunho, e a do envio, depois dele (o cancelado sem envio mantém a criação). Sem ordenação escolhida: pedidos sem data primeiro, depois do evento mais distante para o mais antigo.

**Etapas.** Todo pedido já salvo mostra, abaixo do número, o caminho **Rascunho → CECO → Fornecedor → Aprovado → Recebido**, cada etapa como concluída, atual ou pendente. A etapa atual é a do status; no pedido recebido, todas estão concluídas. No rejeitado ou cancelado, a etapa em que parou aparece como "Rejeitado aqui" ou "Cancelado aqui", deduzida do histórico (submissão e aprovações já registradas); sem o histórico, o indicador não aparece. Em tela muito estreita, as legendas sob os nomes são ocultadas.

**Rascunho.**

1. Cabeçalho com número e status, seguido das etapas.
2. Problemas a corrigir, quando houver.
3. Título, descrição, unidade, equipe, local (com o endereço), fornecedor, data e hora.
4. Na mesma linha, participantes e, somente leitura, valor total, quantidade de itens e data de criação.
5. Uma linha de botões: **Salvar ▼**, **Adicionar item** (só com o fornecedor salvo), **Mais ▼** e **Voltar**. O menu **Mais** reúne **Enviar para aprovação**, **Cancelar** e **Clonar**, conforme o permitido.
6. Itens: número, produto, quantidade, máximo, preço estimado, total e total geral, com Editar e Remover.
7. Histórico, quando houver.

**Fora do rascunho** (ou rascunho que o usuário não pode alterar): botões no topo, ao lado do número — **Aprovar**, **Confirmar recebimento**, **Rejeitar**, **Cancelar**, **Clonar**, **Baixar PDF** (se não for rascunho) e **Voltar** —, detalhes do pedido com o **Histórico de aprovação** ao lado, e os itens abaixo.

**Itens da lista.** A primeira coluna numera os itens (01, 02…), em ordem de nome do produto; o número é a posição na lista e pode mudar quando o rascunho ganha ou perde um produto.

**Cores do status.** No PDF, a etiqueta usa o fundo e o texto abaixo. Na tela, a mesma cor aparece no ponto e, esmaecida, no fundo da etiqueta (no tema escuro, o ponto do Cancelado é mais claro, e o do Rascunho é um cinza um pouco mais forte nos dois):

| Status | Fundo | Texto |
|---|---|---|
| Rascunho | `#D1D5DB` | escuro |
| Aguardando CECO | `#F59E0B` | escuro |
| Aguardando fornecedor | `#9333EA` | branco |
| Aprovado | `#16A34A` | escuro |
| Rejeitado | `#DC2626` | branco |
| Recebido | `#2563EB` | branco |
| Cancelado | `#374151` | branco |

**Diálogos.** Enviar e cancelar pela listagem pedem a mesma confirmação e a mesma justificativa; se a API recusar o envio, o motivo aparece na própria listagem.

| Ação | Diálogo |
|---|---|
| Enviar para aprovação, Clonar, Remover item, Trocar fornecedor | Confirmação |
| Aprovar em nome do fornecedor, Rejeitar, Cancelar | Justificativa obrigatória (10 caracteres ou mais, sem contar espaços nas pontas), e máximo de 255. Abaixo do campo: em vermelho, "n / 10 caracteres" enquanto faltar (o botão fica desabilitado); em azul, depois disso, quantos caracteres ainda cabem, até "0 caracteres disponíveis", quando o campo não aceita mais texto |
| Aprovar (CECO ou fornecedor) | Confirmação com justificativa opcional |
| Confirmar recebimento | Confirmação com observação opcional |

**Data e hora** usam máscara (`dd/mm/aaaa` e `hh:mm`) e um botão que abre o calendário ou o relógio do navegador. Valor incompleto ou inexistente impede salvar e enviar.

**Itens** são incluídos e alterados em um modal. Na inclusão, a quantidade já vem preenchida com o número de participantes gravado no pedido, e pode ser alterada; sem participantes, fica em branco. A lista mostra só o nome do produto; escolhido o produto, aparecem o preço unitário, a quantidade por pessoa, o máximo para o pedido e, à direita dos campos, a imagem (embaixo, em tela estreita). A recusa da API aparece dentro do modal.

A tela inicial mostra ao aprovador a quantidade de pedidos aguardando sua decisão.

## 16. Implementação no projeto

### 16.1 Cadastros

Usam a cadeia existente (`...ServiceAuthorization` → `CacheDecorator` → `GenericService` → repositório), com o passo a passo do `CLAUDE.md`.

### 16.2 Alcance

- **Não** se usa a regra de autoria (`CreatedInScope`) nos cadastros do módulo: os produtos criados por fornecedores sumiriam para quem tem escopo Unidade.
- O alcance está em `Repositories/Orders/CoffeeBreakScopes.cs`; `VisibleOrders` implementa a seção 5.4.

### 16.3 Pedidos: onde está cada regra

| Arquivo | Responsabilidade |
|---|---|
| `Application/Orders/OrderService.cs` | Autorização de cada operação, quem é gestor, `allowedActions` e e-mails |
| `Application/Orders/OrderPdfDocument.cs` | Desenho do PDF (logo em `Orders/Assets/`) |
| `Persistence/Repositories/Orders/OrderRepository.cs` | Status, prazos, validações, histórico, aprovadores possíveis e cancelamento automático |
| `Persistence/Repositories/Orders/CoffeeBreakScopes.cs` | O que cada usuário enxerga |
| `Domain/Model/More/OrderRules.cs` | Quantidades, dias úteis, prazo CECO, CNPJ e número |
| `Domain/Model/More/ProtectedAccounts.cs` | Ids dos perfis de fábrica |
| `API/Controllers/Orders/OrdersController.cs` | Rotas |
| `API/Services/ExpiredOrdersCancellation.cs` | Execução periódica do cancelamento automático |

- Cada operação grava itens, totais, status e histórico em uma única transação, passando por `cache.Write`.
- A autorização nunca é cacheada.

### 16.4 Frontend

| Arquivo | Conteúdo |
|---|---|
| `Services/orders.ts` | Status, ações do histórico e chamadas à API |
| `Pages/authenticated/orders/` | Listagem, formulário, etapas (`order-steps.ts`), modal de item e campo com máscara |
| `Pages/authenticated/shell/` | Menu lateral e ícones (`menu-icon.ts`) |
| `Pages/authenticated/menu-button/` | Menu **Mais** |
| `Pages/authenticated/split-button/` | **Salvar ▼** |
| `Pages/authenticated/reason-dialog/` | Justificativa obrigatória ou texto opcional, com contador de caracteres |
| `src/tabela.css` | Visual das tabelas e etiquetas, ícones das ações e cores do status (as mesmas de `OrderPdfDocument`) |
| `Pages/authenticated/record-url.ts` | Rotas `/x`, `/x/new` e `/x/:id` |
| `Services/privileges.ts` | Nomes das ações na grade de permissões |

Serviços em `Services/`, chamando URLs relativas `/api/...`. Rotas declaradas antes do `**`.

## 17. Testes e critérios de aceite

Testes de unidade para cálculos (quantidade, dias úteis, CNPJ, número). Testes de integração herdando `ApiTest`, com dados próprios via `Unique(...)`. O relógio deve ser substituível, para testar prazos sem depender do dia da execução.

**Feriados**
- Feriado em dia útil adia a data mínima; excluído ou inativo, deixa de adiar.
- Data repetida é recusada; sem privilégio, gravar responde 403.

**Catálogo**
- Produto sem fornecedor, marca ou categoria é recusado; preço negativo e nome vazio também.
- CNPJ inválido ou repetido é recusado, nos formatos numérico e alfanumérico.
- Usuário de fornecedor não vê nem altera dados de outro fornecedor, nem o limite por participante.
- Usuário de fornecedor não grava fornecedor, marca nem categoria, mesmo com o privilégio.
- Só com privilégio em produtos, a tela traz o fornecedor do usuário, as marcas e as categorias.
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
- Recusa o próprio solicitante (salvo gestor), usuário de outra equipe na etapa CECO e usuário de outro fornecedor.
- Recusa status inesperado, evento já passado (salvo gestor na etapa do fornecedor) e rejeição sem justificativa.
- O gestor decide as duas etapas, inclusive no próprio pedido; na do fornecedor, só com justificativa, e o histórico marca "em nome do fornecedor".
- O fornecedor não vê pedidos antes da aprovação CECO, nem os rejeitados ou cancelados nessa etapa.

**Listagem**
- Cada pedido traz as ações permitidas ao usuário, e a versão devolvida serve para enviar sem abrir o pedido.
- Depois do envio, a data da linha passa a ser a do envio.

**Cancelamento**
- Rascunho e pendências são cancelados com justificativa.
- Pedido aprovado só é cancelado pelo Administrador ou pelo Facilities; o criador não basta.
- Pedido recebido ou rejeitado não é cancelado.
- Pedido cancelado não volta a ser submetido ou aprovado.

**Recebimento**
- Quem recebe vê os aprovados de qualquer unidade, mas não os rascunhos.
- Recusado antes do dia do evento e sem o direito de Receber.
- Depois de recebido, o pedido não é cancelado.

**Cancelamento automático**
- Cancela o pedido aguardando CECO dentro de 24 horas, com autor "Sistema"; não toca no que aguarda o fornecedor.
- A aprovação CECO é recusada dentro do prazo mesmo antes de o serviço rodar.

**Perfis de fábrica**
- Não são excluídos nem dados a usuário de fornecedor.

**Tela**
- As etapas do pedido acompanham o status; no rejeitado ou cancelado, marcam onde parou.
- No rascunho, os botões ficam em uma linha, com o restante no menu **Mais**.
- Aprovar em nome do fornecedor pede justificativa; confirmar recebimento não exige observação.
- A aprovação aceita justificativa opcional, que fica no histórico (tela e PDF); o campo opcional mostra os caracteres disponíveis.
- O contador da justificativa mostra o que falta até 10 e depois o que cabe até 255; a API recusa texto maior.
- Na inclusão de item, a quantidade sugerida é o número de participantes; na alteração, a do item.

**PDF**
- Rascunho não tem PDF; fora do alcance responde 404.
- O histórico de aprovação sai em página própria.

**Clonagem**
- Quem cria com escopo Próprio clona nas suas equipes; sem a unidade ao alcance, o botão não aparece.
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
| 4. Recebimento (6.0) | Status Recebido, perfis de fábrica, gestores do módulo, cancelamento automático e ajustes das telas. | Testes do backend e do frontend passam. |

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

### 20.1 Decisões tomadas em 29 e 30/12/2026

| # | Pergunta | Decisão |
|---|---|---|
| 1 | Gestor aprova o próprio pedido? | Sim, nas duas etapas, inclusive rejeitar. |
| 2 | Como reconhecer o Facilities? | Perfis de fábrica com Id fixo. |
| 3 | Aprovar depois de iniciado o evento? | Só gestor. |
| 4 | Aprovar no lugar do fornecedor? | Justificativa obrigatória e marca no histórico. |
| 5 | Quem cancela? | Criador até antes da aprovação; fora isso, gestor. |
| 6 | Cancelar rejeitado? | Não. |
| 7 | O que o Recebimento enxerga? | Aprovados e recebidos de todas as unidades. |
| 8 | Quem mais recebe? | Gestores, e o próprio criador se tiver o direito; fornecedor nunca. |
| 9 | Como confirmar? | Modal com observação opcional, do dia do evento em diante, sem recusa. |
| 10 | Onde ficam os botões? | No rascunho, em uma linha com o **Mais**; fora dele, no topo. |
| 11 | Quais status o prazo cancela? | Só Aguardando CECO. |
| 12 | Quem aparece no histórico? | "Sistema". |
| 13 | Como contar as 24 horas? | Corridas, no fuso dos eventos, verificadas a cada 15 minutos. |
| 14 | Quem é avisado? | Criador e aprovadores CECO. |
| 15 | Vale para os já atrasados? | Sim. |

## 21. Histórico do documento

| Versão | Mudança |
|---|---|
| Inicial | Objetivo, entidades e classes. |
| 4.0 | Regras de negócio, validações, fluxos e critérios de aceite. |
| 5.0 | Alinhamento ao sistema: perfis e privilégios, endereço no local de evento, fornecedor no sistema, sem migração de dados, contradições resolvidas. |
| 5.1 | Detalhamento: glossário, diagramas, classes, tabelas, alcance por operação, API e DTOs, listas de seleção, mensagens, e-mails, telas, cálculos com exemplos e testes. |
| 6.0 | Status Recebido e ação Receber; perfis de fábrica Facilities e CB Recebimento; gestores decidem as duas etapas e cancelam; aprovação em nome do fornecedor; cancelamento automático a 24 horas; menu Mais; rotas próprias, Salvar e fechar, Snackbar e ordenação dos pedidos. |
| 6.1 | PDF do pedido; coluna de quantidade de itens e numeração dos itens; cores do status; contador da justificativa e máximo de 255 caracteres; quantidade sugerida no item; histórico de aprovação no PDF; justificativa opcional na aprovação; Criar com escopo Próprio vale como Equipe; migration com fornecedores e produtos de exemplo; listas da tela de produtos independentes dos privilégios nos cadastros; fornecedor, marcas e categorias só podem ser gravados por usuários internos. |
| 6.2 | Menu lateral com ícones, módulos que abrem um por vez, opção de recolher pelo logo e conta no rodapé, sem barra superior; indicador das etapas na tela do pedido. |
| 6.3 | Listagens com novo visual, ações em ícones na primeira coluna e cartões em tela estreita; paleta única e botão de tema; Voltar nos formulários; pedidos com autor, data de criação ou envio e ações na linha. |
| 5.2 | Cadastro de feriados no cálculo da antecedência; botão Atualizar nas listagens; formulário do pedido com totais, máscara de data e hora, modais de item e botões reunidos; script de dados de exemplo. |

## 22. Guia rápido: quem pode fazer o quê

**Criei um pedido e quero enviá-lo.** Preencha equipe, local, fornecedor, data, hora, participantes e ao menos um item; salve e use **Mais → Enviar para aprovação**. O evento precisa estar a 3 dias úteis completos, e precisa existir outro aprovador na equipe e no fornecedor.

**Sou da equipe (CECO).** Em Pedidos, marque "Aguardando minha aprovação". Aprove (a justificativa é opcional) ou rejeite (obrigatória) até 24 horas antes do evento; depois disso o sistema cancela.

**Sou o fornecedor.** Você vê o pedido depois da aprovação CECO. Aprove antes do início do evento (a justificativa é opcional), ou rejeite com justificativa.

**Sou do Facilities.** Você decide qualquer etapa, inclusive dos seus pedidos, e cancela qualquer pedido ainda não recebido. Ao aprovar pelo fornecedor, explique o motivo.

**Recebi a entrega.** Com o perfil CB Recebimento, abra o pedido aprovado, no dia do evento ou depois, e use **Confirmar recebimento**.

**Preciso corrigir um pedido enviado.** Cancele-o e use **Clonar**: o novo rascunho vem com os dados e os preços atuais.

**Meu pedido foi cancelado pelo "Sistema".** Ele não recebeu a aprovação CECO até 24 horas antes do evento. Clone-o e escolha uma nova data.

## 23. Implantação da versão 6.0

1. Pare a API.
2. Faça backup do banco.
3. Em `Back/`: `dotnet ef database update -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API`.
4. Suba a API. Na subida, os pedidos em Aguardando CECO vencidos ou a menos de 24 horas são **cancelados, sem como desfazer**, e os e-mails são enviados. Para saber antes quais são:

```sql
SELECT Number, Title, EventDate, EventStartTime
FROM Orders
WHERE IsDeleted = 0 AND Status = 2 AND EventDate <= DATEADD(day, 1, CAST(GETDATE() AS date));
```

5. Atribua o perfil **CB Recebimento** a quem confirma as entregas.
6. Revise quem tem o perfil **Facilities**: ele passa a valer para todas as unidades.

Desfazer a migration não devolve o perfil Facilities anterior e falha se o histórico já tiver ações automáticas. Para voltar atrás, restaure o backup.

## 24. Limitações conhecidas

- A proibição de aprovar o próprio pedido vale para quem o **criou**. Quem edita ou submete o rascunho de outra pessoa ainda pode aprovar a etapa CECO, se for da equipe e tiver o direito.
- Não há limite de alçada por valor.
- O cancelamento automático só roda com a API no ar; ao subir, ela processa o que ficou para trás.
- E-mails não são reenviados quando o envio falha.
- Não há recusa de entrega, recebimento parcial nem desfazer o recebimento.
- Quem é Facilities não conta como aprovador CECO na submissão, mesmo sendo da equipe.
- O cache é em memória: o sistema supõe uma única instância da API.
- O PDF usa a Consolas do Windows: hospedar a API em outro sistema exige embutir uma fonte.
