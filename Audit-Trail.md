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