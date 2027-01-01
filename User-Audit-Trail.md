# Histórico de Alterações (Audit Trail).

Quero implementar um sistema de versionamento e auditoria
de registros na minha aplicação.

## OBJETIVO:

Sempre que um registro da tabela "usuarios" for alterado,
o sistema deverá preservar automaticamente a versão
anterior do cadastro antes de salvar os novos dados.

### 1. FUNCIONAMENTO

Quando ocorrer uma atualização na tabela "usuarios",
o sistema deverá:

- Buscar os dados atuais do registro.
- Comparar os dados atuais com os novos dados.
- Identificar quais campos foram modificados.
- Caso exista alguma alteração, salvar uma cópia
  completa do registro anterior em uma tabela de histórico.
- Somente depois atualizar o registro original.
- Registrar quem realizou a alteração.
- Registrar a data e hora da alteração.

### 2. CAMPOS MONITORADOS

Inicialmente, quero monitorar os seguintes campos:

- primeiro nome
- sobrenome
- cpf
- data nascimento
- telefone
- cargo

A arquitetura deverá permitir adicionar novos campos
monitorados futuramente.

### 3. TABELA DE HISTÓRICO

Criar uma tabela chamada "usuarios_historico".

Cada registro deverá conter:

- UserHistoryId: Identificador do histórico
- UserId: ID do usuário original
- Version: Número sequencial da versão
- PreviousData: JSON com os dados anteriores do cadastro
- NewData: JSON com os dados atualizados do cadastro
- ChangedFields: Lista dos campos modificados
- ChangedBy: ID do usuário que realizou a alteração
- ChangedAt: Data e hora da alteração

### 4. REGRAS IMPORTANTES

- Não gerar histórico quando nenhum dado for alterado.
- Cada atualização deverá gerar uma nova versão.
- O histórico não poderá ser editado ou excluído
  por usuários comuns.
- A gravação do histórico e a atualização do usuário
  deverão ocorrer na mesma transação do banco.
- Se qualquer operação falhar, ambas deverão
  ser canceladas.
- O sistema deverá funcionar mesmo quando a atualização
  ocorrer por diferentes partes da aplicação.
- Evitar problemas de concorrência quando duas
  atualizações ocorrerem simultaneamente.
- Preservar os registros históricos de forma segura,
  considerando a LGPD e a proteção de dados pessoais.

### 5. CONSULTA DO HISTÓRICO

Quero que seja possível consultar o histórico
de alterações de cada usuário.

Exemplo:

Usuário ID: a09cd386-df7d-41df-8641-d4eea3f7ef3a

Versão 1:
Nome: João
Sobrenome: Silva
Cargo: Analista

Versão 2:
Nome: João
Sobrenome: Silva
Cargo: Supervisor

Versão 3:
Nome: João
Sobrenome: Santos
Cargo: Supervisor

#### O sistema deverá permitir identificar:

- Qual era o valor anterior.
- Qual é o novo valor.
- Quem realizou a alteração.
- Quando a alteração aconteceu.
- Qual versão do cadastro foi modificada.

### 6. INTERFACE

Na tela de detalhes do usuário, adicionar uma aba chamada "Histórico de Alterações".

Ao acessar essa aba, apresentar as versões do cadastro em ordem cronológica do mais recente para o mais antigo.

Permitir visualizar as diferenças entre duas versões, destacando os campos alterados.

### 7. IMPLEMENTAÇÃO

Antes de implementar:

- Analise a arquitetura atual da aplicação.
- Identifique o banco de dados utilizado.
- Verifique como as atualizações são realizadas.
- Escolha a abordagem mais segura e adequada.
- Reutilize os padrões existentes no projeto.
- Não altere funcionalidades que já funcionam.

Implemente o recurso de forma modular, reutilizável e preparada para expansão futura.

Considere que a mesma solicitação hoje feita para usuários no futuro poderá ser feita para outras tabelas.

Inclua testes para garantir que nenhuma alteração seja realizada sem o devido registro no histórico.

---

# Implementação

> As seções de 1 a 7 acima são o pedido original, mantido como foi escrito. Daqui em diante está o que foi construído, onde o pedido precisou de adaptação e o que ficou de fora. Onde houver diferença, vale esta parte.

## 8. Situação

| Item | Situação |
|---|---|
| Registro automático das alterações | Implementado |
| Consulta pela API | Implementada: `GET /api/users/{id}/history` |
| Aba "Histórico de Alterações" | Implementada na edição do usuário (`/users/:id`) |
| Comparação entre duas versões | Implementada |
| Proteção contra alteração e exclusão | Implementada na aplicação e no banco |
| Testes | `AuditTrailTests` (API e banco) e `user-history.spec.ts` (tela) |
| Migration | `20270101181703_HistoricoDoUsuario` |
| Retenção, eliminação e criptografia (LGPD) | **Não implementadas**: dependem de decisão do negócio (seção 17) |

## 9. Adaptações em relação ao pedido

| O pedido diz | O que foi feito | Por quê |
|---|---|---|
| Tabela `usuarios` | `Users` | É a tabela que existe; o projeto usa identificadores em inglês |
| Tabela `usuarios_historico` | `UserHistory` | Mesmo padrão. As colunas têm os nomes pedidos |
| "Cópia completa do registro anterior" | Cópia só dos campos monitorados | Uma cópia completa levaria hash de senha e `SecurityStamp` para o histórico, contra a exigência de LGPD |
| "Não gerar histórico sem alteração" e "cada atualização gera versão" | Só mudança em campo monitorado gera versão | Conciliar as duas regras quando muda apenas um campo não monitorado |
| Exemplo com 3 versões | A versão 1 é o cadastro original; a primeira alteração cria a versão 2 | Não há linha no histórico na criação do usuário |
| `Version` | Número sequencial por usuário | Não é o `version` da API, que é o `RowVersion` usado para concorrência |
| "Tela de detalhes do usuário" | Abas **Dados** e **Histórico de Alterações** na edição | Não existe tela só de detalhes |
| "Telefone" | `MobilePhone` (celular) | É o único telefone do usuário |
| CPF e data de nascimento | Acrescentados ao usuário, opcionais | Não existiam no cadastro (migration `NascimentoECpfDoUsuario`) |
| "Somente depois atualizar o registro original" | Histórico e alteração vão no mesmo `SaveChanges` | Uma transação só: ou os dois são gravados, ou nenhum |

## 10. Campos monitorados

| Campo no banco | Nome no JSON | Rótulo na tela | Regra do campo |
|---|---|---|---|
| `FirstName` | `firstName` | Nome | Obrigatório, até 80 |
| `LastName` | `lastName` | Sobrenome | Obrigatório, até 80 |
| `Cpf` | `cpf` | CPF | Opcional; 11 dígitos com verificadores corretos; gravado sem pontuação |
| `BirthDate` | `birthDate` | Data de nascimento | Opcional; de 01/01/1900 até hoje |
| `MobilePhone` | `mobilePhone` | Celular | Opcional; de 8 a 15 dígitos, até 20 caracteres |
| `Position` | `position` | Cargo | Obrigatório, até 80 |

Vazio e nulo contam como o mesmo "não informado": trocar um pelo outro não gera versão.

**Não são monitorados:** e-mail (não pode ser alterado), senha, bloqueio e desbloqueio, perfis (inclusive o de Administrador), unidades, equipes, último acesso e exclusão. Para uma auditoria de segurança, vale avaliar bloqueio e perfis; os perfis são outra tabela e pediriam histórico próprio.

### E-mail

O e-mail identifica a conta e **nunca muda** depois do cadastro, por isso não faz parte do histórico. A API responde 400 ("O e-mail não pode ser alterado."), o EF recusa qualquer alteração e a tela mostra o campo só para leitura. Diferença apenas de maiúsculas e minúsculas é aceita sem mudar o valor gravado. O índice `IX_Users_Email` é único entre os usuários não excluídos.

## 11. Arquitetura

O registro fica no ponto por onde passam todas as gravações do EF Core: o `AppDbContext.SaveChangesAsync`. Não depende de cada tela ou serviço lembrar de registrar.

```mermaid
sequenceDiagram
    participant T as Tela ou serviço
    participant C as AppDbContext
    participant R as ChangeRecorder
    participant B as SQL Server
    T->>C: SaveChangesAsync
    C->>R: Record
    R->>B: lê os valores atuais do registro
    R->>R: compara os campos monitorados
    R-->>C: linha de histórico (se algo mudou)
    C->>B: UPDATE e INSERT na mesma transação
    B-->>T: sucesso, ou desfaz os dois
```

| Peça | Papel |
|---|---|
| `Domain/Model/Entities/Audit/ChangeHistory.cs` | `ChangeHistory` (base) e `UserHistory` |
| `Persistence/Auditing/AuditRules.cs` | Quais entidades e campos são monitorados |
| `Persistence/Auditing/ChangeRecorder.cs` | Compara e monta a linha de histórico |
| `Persistence/Auditing/ChangeHistoryQueries.cs` | Consulta, da mais recente para a mais antiga |
| `Persistence/Configuration/Audit/UserHistoryConfiguration.cs` | Tabela, índices e chaves |
| `Application/Users/UserHistoryService.cs` | Autorização da consulta |
| `API/Controllers/Users/UsersController.cs` | Rota de consulta |
| `Pages/authenticated/users/user-history.*` | Aba do histórico e comparação |

Passam pelo histórico: a edição em `/users`, o **Meu perfil** (`/profile`) e qualquer código futuro que grave pelo EF, inclusive uma entidade anexada sem leitura prévia (o valor anterior é lido do banco).

**Quem grava precisa informar o autor:** `UpdatedById` e `UpdatedAt` na própria gravação. Sem eles, a alteração de um campo monitorado é recusada e nada é salvo.

### Alternativas descartadas

| Alternativa | Motivo |
|---|---|
| Tabelas temporais do SQL Server | Copiam o registro inteiro, com o hash da senha, e não têm número de versão nem lista de campos alterados |
| Triggers que gravam o histórico | Cobririam o SQL direto, mas complicam saber quem alterou e precisariam ser reescritas a cada tabela |

## 12. Tabela `UserHistory`

| Coluna | Tipo | Conteúdo |
|---|---|---|
| `UserHistoryId` | `uniqueidentifier`, chave | Identificador da linha |
| `UserId` | `uniqueidentifier` | Usuário alterado (FK para `Users`) |
| `Version` | `int` | Versão criada pela alteração, a partir de 2 |
| `PreviousData` | `nvarchar(max)` | JSON com os campos monitorados antes |
| `NewData` | `nvarchar(max)` | JSON com os campos monitorados depois |
| `ChangedFields` | `nvarchar(500)` | Lista JSON dos campos que mudaram |
| `ChangedBy` | `uniqueidentifier` | Quem alterou (FK para `Users`) |
| `ChangedAt` | `datetime2` | Data e hora em UTC |

- Índice único em (`UserId`, `Version`) e índice em `ChangedBy`.
- Chaves estrangeiras com `Restrict`: um usuário com histórico (como alvo ou como autor) não pode ser apagado fisicamente. A exclusão pela aplicação é lógica e não é afetada; o histórico permanece.
- O trigger `TR_UserHistory_SomenteLeitura` recusa `UPDATE` e `DELETE` (erro 51000).

Consulta direta no banco, para suporte:

```sql
SELECT h.[Version], h.[ChangedAt], a.[FirstName] + ' ' + a.[LastName] AS AlteradoPor,
       h.[ChangedFields], h.[PreviousData], h.[NewData]
FROM [UserHistory] h
JOIN [Users] a ON a.[UserId] = h.[ChangedBy]
WHERE h.[UserId] = 'a09cd386-df7d-41df-8641-d4eea3f7ef3a'
ORDER BY h.[Version] DESC;
```

## 13. API

`GET /api/users/{id}/history` devolve todas as alterações do usuário, da mais recente para a mais antiga, sem paginação.

```json
[
  {
    "version": 2,
    "changedAt": "2027-01-01T18:00:00Z",
    "changedById": "00000000-0000-0000-0000-000000000000",
    "changedByName": "Nome de quem alterou",
    "previousData": {
      "firstName": "João", "lastName": "Silva", "cpf": null,
      "birthDate": null, "mobilePhone": null, "position": "Analista"
    },
    "newData": {
      "firstName": "João", "lastName": "Silva", "cpf": null,
      "birthDate": null, "mobilePhone": null, "position": "Supervisor"
    },
    "changedFields": ["position"]
  }
]
```

| Situação | Resposta |
|---|---|
| Sem sessão | 401 |
| Sem Consultar em `/users`, ou com troca de senha pendente | 403 |
| Usuário inexistente ou fora do alcance | 404 |
| Usuário sem alterações | 200 com lista vazia |

Não há rota para criar, alterar ou excluir histórico.

### Quem enxerga

A regra é a mesma de consultar o cadastro: Consultar em `/users`, com o usuário dentro do escopo (Próprios, Equipe, Unidade ou Todos). **Atenção:** o perfil `Usuário` do seed tem Listar e Consultar em `/users` com escopo Equipe, então quem tem esse perfil vê o CPF, a data de nascimento e o histórico dos colegas de equipe. Ver a seção 17.

## 14. Tela

Na edição do usuário, a aba **Histórico de Alterações** traz:

1. **Comparar versões:** escolha **De** e **Para** entre todas as versões, inclusive a 1. Todos os campos monitorados aparecem, e os diferentes ficam destacados e marcados como "alterado". Começa comparando a atual com a anterior.
2. **Alterações:** uma por versão, da mais recente para a mais antiga, com data, hora, autor e a tabela **Campo | Valor anterior | Novo valor**.

Sem alterações, a aba avisa que o histórico vale a partir da implantação. Os dados são buscados a cada abertura da aba. Cadastro novo não tem abas.

## 15. Concorrência e transação

- O usuário tem `RowVersion`: a segunda de duas gravações simultâneas recebe 409 e não grava nem a alteração nem o histórico.
- O índice único (`UserId`, `Version`) impede duas versões com o mesmo número.
- Se a gravação falha, a linha de histórico preparada é descartada do contexto.

## 16. Como expandir

**Novo campo monitorado do usuário**

1. Acrescente a propriedade em `AuditRules.All`.
2. Acrescente o rótulo (e o formato, se precisar) em `user-history.ts`.
3. Confira que quem grava o campo define `UpdatedById` e `UpdatedAt`.

Não precisa de migration. As versões antigas não têm o campo.

**Nova tabela**

1. Classe que herda `ChangeHistory` e a configuração com `ChangeHistoryConfiguration.Configure`.
2. `DbSet` no `AppDbContext` e regra em `AuditRules` (a entidade precisa herdar `BaseEntity`).
3. Migration, **com o trigger de somente leitura** (copie o de `HistoricoDoUsuario`; o EF não o gera sozinho).
4. Consulta no repositório, serviço de autorização e rota.
5. Tela e testes.

## 17. Segurança e LGPD

**Feito**

- Só os campos monitorados são copiados; senha e dados de sessão nunca.
- Inclusão apenas, na aplicação e no banco.
- Consulta sujeita à mesma autorização do cadastro, sem cache.

**Em aberto, para decisão do negócio ou de quem responde pela LGPD**

1. **Retenção:** o histórico não expira.
2. **Eliminação a pedido do titular:** conflita com a imutabilidade. Hoje exige um administrador do banco desativar o trigger, remover ou anonimizar as linhas e reativá-lo.
3. **Criptografia:** CPF e nascimento não têm criptografia própria, no cadastro nem no histórico.
4. **Quem vê dados pessoais:** com o seed atual, o perfil `Usuário` alcança os dados dos colegas de equipe. Pode-se retirar o Consultar desse perfil ou esconder CPF e nascimento de quem não administra a conta.
5. **Registro de consultas:** quem apenas consulta o histórico não é registrado.

## 18. Limites conhecidos

- O histórico começa na implantação; não há como recuperar alterações anteriores.
- `UPDATE` por SQL direto e `ExecuteUpdate` do EF não passam pelo histórico. O teste `Nenhum_ExecuteUpdate_altera_campo_monitorado` falha se um `ExecuteUpdate` do código mirar um campo monitorado; SQL direto não é coberto.
- Quem tem direitos de administração no banco consegue desativar o trigger.
- `Down` da migration apaga a tabela e todo o histórico.

## 19. Testes

| Teste (`AuditTrailTests`) | O que garante |
|---|---|
| `Alteracao_guarda_o_antes_o_depois_quem_e_quando` | Valores, versões, autor, horário e só os 6 campos |
| `Sem_mudanca_em_campo_monitorado_nao_ha_historico` | Gravar sem mudança, ou só bloquear, não gera versão |
| `O_perfil_tambem_registra_e_o_autor_e_o_proprio_usuario` | **Meu perfil** também registra |
| `Gravacao_direta_pelo_contexto_tambem_registra` | Gravação fora das telas registra |
| `Sem_autor_nada_e_gravado` | Sem autor, nada é salvo |
| `Conflito_de_versao_desfaz_a_alteracao_e_o_historico_juntos` | Concorrência e transação |
| `O_historico_nao_se_altera_nem_se_exclui` | Bloqueio na aplicação e no trigger |
| `Ver_o_historico_segue_a_permissao_de_ver_o_usuario` | Autorização |
| `Nenhum_ExecuteUpdate_altera_campo_monitorado` | Atalho que escaparia do registro |

O bloqueio do e-mail é coberto por `UserEmailTests`, e a comparação na tela, por `user-history.spec.ts`.

## 20. Implantação

```shell
cd Back
dotnet ef database update -p 04-Data/CoffeeBreak.Persistence -s 01-FrontEnd/CoffeeBreak.API
```

Aplique a migration **antes** de subir o código novo: sem a tabela, alterar um campo monitorado falha. Depois, reinicie a API.
