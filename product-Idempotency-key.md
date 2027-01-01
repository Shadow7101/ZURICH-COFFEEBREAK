# Solicitação: Exportação e importação inteligente de produtos por fornecedor

Preciso implementar, no módulo de Produtos, uma funcionalidade que permita exportar e importar produtos de um fornecedor utilizando arquivos CSV.

## Objetivo

Permitir a atualização em massa dos produtos existentes e o cadastro automático de novos produtos, garantindo integridade dos dados, rastreabilidade e comportamento idempotente.

#### Requisitos funcionais
1) Permitir selecionar um fornecedor e exportar todos os seus produtos para download em formato CSV.
2) O arquivo exportado deve conter os campos necessários para edição e atualização dos produtos, incluindo uma chave única, estável e imutável de sincronização.
3) Permitir importar o arquivo CSV posteriormente, mantendo a associação ao fornecedor selecionado.
4) Durante a importação, identificar os produtos existentes por meio da chave de sincronização e atualizar seus dados.
5) Identificar produtos novos, cadastrá-los automaticamente e gerar suas respectivas chaves de sincronização.
6) Impedir a criação de produtos duplicados.
7) Garantir que a importação repetida do mesmo arquivo não provoque duplicações ou alterações desnecessárias.
8) Validar se os produtos identificados pertencem ao fornecedor selecionado.
9 ) Impedir que chaves inválidas ou desconhecidas sejam interpretadas automaticamente como novos produtos.
10) Apresentar uma prévia da importação, informando:
	- Quantidade de produtos novos.
	- Quantidade de produtos que serão atualizados.
	- Quantidade de produtos sem alterações.
	- Quantidade de registros inválidos.
	- Quantidade de possíveis duplicidades.
11) Permitir confirmar a importação somente após a validação.
12) Disponibilizar um relatório com o resultado do processamento, incluindo erros por linha.

#### Requisitos técnicos

Implementar o mecanismo considerando:

- Estratégia de UPSERT.
- Identificação única por produto e fornecedor.
- Chaves de sincronização permanentes.
- Idempotência das operações.
- Integridade referencial.
- Validação de dados.
- Controle de concorrência.
- Processamento eficiente de grandes volumes.
- Transações e tratamento de falhas.
- Histórico e auditoria das importações.
- Segurança no processamento de arquivos CSV.
- Preservação de relacionamentos existentes.

Distinguir a chave de identificação permanente do produto de uma eventual chave de idempotência utilizada para controlar tentativas repetidas de processamento de um arquivo.

#### Regras importantes

- A importação não deve excluir produtos automaticamente.
- O ID interno dos produtos existentes deve ser preservado.
- Produtos novos devem receber identificadores únicos.
- Não devem ocorrer duplicações em importações repetidas.
- Campos internos e relacionamentos não devem ser sobrescritos indevidamente.
- O CSV deve permitir exportação, edição e reimportação sem perda de integridade.
- A ausência de uma chave deve ser tratada como possível novo produto, sujeita às validações de duplicidade.
- Chaves desconhecidas devem gerar erro de validação, não novos cadastros automáticos.


#### Etapa obrigatória: análise de viabilidade

Antes de implementar qualquer alteração, analise a arquitetura existente do projeto.

Investigue:

1) Como os produtos são armazenados atualmente.
2) Como funciona o relacionamento entre produtos e fornecedores.
3) Quais identificadores já existem.
4) Se existe algum mecanismo de importação ou exportação reutilizável.
5) Quais componentes, serviços e bibliotecas podem ser reaproveitados.
6) Quais alterações serão necessárias no banco de dados.
7) Quais riscos existem para os dados já cadastrados.
8) Qual a estratégia mais segura para implementar a funcionalidade sem comprometer os recursos existentes.

#### Entregue inicialmente:

- Diagnóstico da estrutura atual.
- Análise de viabilidade técnica.
- Arquitetura proposta.
- Estratégia de identificação e idempotência.
- Alterações necessárias no banco de dados.
- Fluxo completo de exportação e importação.
- Riscos identificados e respectivas soluções.
- Plano de implementação dividido em etapas.
- Critérios de aceitação e testes recomendados.

> Importante: não inicie a implementação antes de concluir a análise técnica e apresentar a solução recomendada.

---

# Análise de viabilidade

Feita sobre o código antes da implementação.

## 1. Diagnóstico da estrutura atual

| Pergunta | Resposta |
|---|---|
| Como os produtos são armazenados | Tabela `Products`: fornecedor, marca, categoria, nome (150), descrição (2000), preço `decimal(18,2)`, limite por participante, unidade de medida, auditoria, exclusão lógica (`IsDeleted`) e versão (`RowVersion`). A imagem fica em `ProductImages` (1:1). |
| Relacionamento com fornecedores | Cada produto tem um único `SupplierId`, que não muda depois do cadastro. Nome único por fornecedor entre os não excluídos (índice filtrado). O usuário de fornecedor só alcança os próprios produtos (`VisibleProducts`). |
| Identificadores existentes | `ProductId` (GUID), gerado pela aplicação. Não há código externo, SKU nem código de barras. |
| Importação ou exportação reutilizável | Nenhuma. Há envio de arquivo (imagem do produto) e download (PDF do pedido), que serviram de modelo. |
| Componentes e bibliotecas reaproveitados | `Authorizer` e as permissões de `/products`, `ICoffeeBreakAccess`, `DataCache.Write`, `ProblemDetails`, CSRF, `ConfirmDialog`, `Snackbar` e os estilos de listagem. Nenhuma dependência nova: o CSV é lido e gravado por código próprio (RFC 4180). |
| Alterações no banco | Uma tabela nova, `ProductImports`. `Products` não muda. |
| Riscos para os dados cadastrados | Sobrescrever alteração mais recente com um arquivo antigo, duplicar produtos, alterar produtos de outro fornecedor, mudar o limite por participante e injeção de fórmulas no CSV. Tratados na seção 5. |
| Estratégia mais segura | Migration só com tabela nova; prévia sem gravação; confirmação em uma única transação; nunca excluir. |

**Conclusão: viável**, sem mudar o que já existe.

## 2. Arquitetura proposta

| Camada | Arquivo | Papel |
|---|---|---|
| Domain | `Model/More/Csv.cs` | Leitura e escrita do CSV, limites e neutralização de fórmulas |
| Domain | `Model/More/ProductSheet.cs` | Colunas, exportação e análise linha a linha (não grava) |
| Domain | `Entities/CoffeeBreak/ProductImport.cs` | Prévia e histórico |
| Persistence | `Repositories/Orders/ProductImportRepository.cs` | Dados para a análise e gravação |
| Application | `Orders/ProductImportService.cs` | Permissão, alcance, prévia, confirmação e relatório |
| API | `Controllers/Orders/ProductImportsController.cs` | Rotas |
| Frontend | `Pages/authenticated/catalog/product-import.*` e `Services/product-import.ts` | Tela `/products/import` |

## 3. Identificação e idempotência

São duas chaves diferentes:

- **Chave de sincronização (permanente):** o próprio `ProductId`, na coluna `Chave`. É único, imutável e nunca reutilizado (a exclusão é lógica). Criar outra coluna só duplicaria o identificador.
- **Chave de processamento (idempotência):** o `ProductImportId` de cada prévia. Confirmar de novo devolve o resultado gravado, sem reprocessar. A versão da linha (`rowversion`) impede que duas confirmações simultâneas apliquem o arquivo duas vezes.

Proteções complementares:

| Situação | Comportamento |
|---|---|
| Linha igual ao produto atual | Sem alteração; nada é gravado |
| Linha diferente e `Versão` antiga | Inválida: o produto mudou depois da exportação |
| Sem chave, nome já existente com os mesmos dados | Sem alteração |
| Sem chave, nome já existente com dados diferentes | Possível duplicidade; não grava |
| Mesmo arquivo (SHA-256) reenviado | Avisa quando já foi importado; as linhas que ele cadastrou não são recriadas, mesmo que o produto tenha sido renomeado ou excluído |
| Chave inválida, desconhecida, de outro fornecedor ou de produto excluído | Inválida; nunca vira cadastro novo |
| Mesma chave ou mesmo nome em duas linhas | Recusadas |

A estratégia é um UPSERT por `(SupplierId, ProductId)` feito pela aplicação, e não `MERGE` em SQL: assim as regras de negócio, a auditoria e a versão continuam valendo.

## 4. Banco de dados

Migration `ImportacaoDeProdutos`, apenas aditiva:

`ProductImports` (`ProductImportId`, `SupplierId`, `CreatedAt`, `CreatedById`, `AppliedAt`, `FileName`, `FileHash`, `Content`, `Result`, `NewCount`, `UpdatedCount`, `UnchangedCount`, `InvalidCount`, `DuplicateCount`, `RowVersion`), com chaves estrangeiras restritivas para `Suppliers` e `Users` e índices por `(SupplierId, FileHash)` e `(SupplierId, AppliedAt)`.

`Content` guarda o arquivo só até a confirmação. Prévias não confirmadas expiram em 24 horas. `Result` guarda o resultado por linha, com os valores antes e depois.

## 5. Riscos e soluções

| Risco | Solução |
|---|---|
| Arquivo antigo sobrescrever alteração recente | Coluna `Versão` na análise e `rowversion` na gravação |
| Duplicação por reimportação ou concorrência | Itens da seção 3 e o índice único `(SupplierId, Name)` |
| Acesso a produtos de outro fornecedor | Alcance conferido na exportação, prévia, confirmação, histórico e relatório; chave de fora é inválida |
| Fornecedor aumentar o limite por participante | A coluna é ignorada para ele; produto novo começa com 1 |
| Fórmulas maliciosas na planilha (CSV injection) | Células iniciadas por `= + - @` saem com apóstrofo, retirado na volta |
| Arquivo grande ou malformado | 5 MB e 5.000 linhas; colunas desconhecidas, repetidas ou faltando recusam o arquivo |
| Falha no meio da gravação | Uma transação para produtos e histórico |
| Acentos corrompidos pelo Excel | UTF-8 com BOM; Windows-1252 também é aceito |

## 6. Fluxo

1. Na listagem de produtos, **Importar e exportar**.
2. Escolher o fornecedor (o usuário de fornecedor já vem com o próprio) e **Exportar CSV**.
3. Editar a planilha. Para um produto novo, deixar `Chave` e `Versão` em branco.
4. Enviar o arquivo em **Analisar arquivo**: a prévia mostra novos, a atualizar, sem alteração, inválidos e possíveis duplicidades, com o motivo por linha. Nada é gravado.
5. **Confirmar importação**: o arquivo é reanalisado contra o banco atual; as linhas novas e alteradas são gravadas.
6. Ver o resultado, **Baixar relatório** e consultar **Importações anteriores**.

| Rota | Permissão em `/products` |
|---|---|
| `GET /api/products/export?supplierId=` | Consultar |
| `POST /api/products/imports` (multipart `supplierId`, `file`) | Listar e Cadastrar ou Alterar |
| `POST /api/products/imports/{id}/confirm` | Idem, e ter feito a prévia |
| `GET /api/products/imports?supplierId=` | Consultar |
| `GET /api/products/imports/{id}` e `/report` | Consultar |

### Formato do arquivo

Separador `;` (a vírgula também é aceita), UTF-8.

| Coluna | Obrigatória | Observação |
|---|---|---|
| `Chave` | coluna sim, valor não | Vazia = produto novo |
| `Versão` | coluna sim, valor não | Não editar; exigida para alterar |
| `Nome` | sim | 2 a 150 caracteres |
| `Marca` e `Categoria` | sim | Pelo nome; não são criadas pela importação |
| `Preço` | sim | `4,50`, `1.234,50` ou `R$ 4,50`; até duas casas |
| `Unidade de medida` | não | Unidade, Pacote, Bandeja ou Litro |
| `Limite por participante` | não | 1 a 1000 |
| `Descrição` | não | Presente e vazia apaga a descrição |
| `Ativo` | não | Sim ou Não |

Coluna opcional ausente, ou célula vazia de unidade, limite e ativo, mantém o valor atual (no cadastro novo: Unidade, 1 e Sim).

## 7. Critérios de aceitação e testes

| Critério | Teste |
|---|---|
| Reimportar o exportado não altera nada | `Reimportar_o_exportado_nao_altera_nada` |
| Atualiza, cadastra e repetir não duplica | `Atualiza_cadastra_e_repetir_nao_duplica` |
| ID, limite e descrição preservados; troca de marca e categoria | `Troca_marca_e_categoria_preservando_o_produto` |
| Confirmações simultâneas aplicam uma vez | `Confirmacoes_simultaneas_aplicam_uma_vez` |
| Chave desconhecida ou de outro fornecedor não cadastra | `Chave_desconhecida_ou_de_outro_fornecedor_nao_cadastra` |
| Duplicidades não são gravadas | `Duplicidades_nao_sao_gravadas` |
| Alteração posterior à exportação não é sobrescrita | `Alteracao_feita_depois_da_exportacao_nao_e_sobrescrita` |
| Fornecedor só alcança o próprio e não muda o limite | `Fornecedor_so_alcanca_o_proprio_e_nao_muda_o_limite` |
| Sem permissão de gravar, só consulta | `Sem_permissao_de_gravar_so_consulta` |
| Arquivo fora do modelo é recusado | `Arquivo_fora_do_modelo_e_recusado` |
| Grandes volumes | `Cinco_mil_linhas_em_uma_importacao` |
| CSV, fórmulas, codificação e preços | `Unit/CsvTests` |
| Prévia e confirmação na tela | `product-import.spec.ts` |

---

# Relatório de implementação

**Data:** 01/01/2027. **Situação:** implementado, com a migration aplicada no banco de desenvolvimento.

## Plano executado

1. CSV e análise no domínio.
2. Tabela `ProductImports` e migration.
3. Serviço, repositório e rotas.
4. Tela, rota e botão no frontend.
5. Testes e documentação.

## Resultado

| Requisito | Situação |
|---|---|
| 1 a 5. Exportar, importar, atualizar e cadastrar | Atendido |
| 6 e 7. Sem duplicação; repetição inofensiva | Atendido |
| 8 e 9. Fornecedor validado; chave desconhecida é erro | Atendido |
| 10 e 11. Prévia e confirmação | Atendido |
| 12. Relatório por linha | Atendido, na tela e em CSV |

Testes: 190 no backend e 137 no frontend, todos passando. Prévia, confirmação e nova prévia de 5.000 linhas levaram cerca de 2 segundos no LocalDB. A tela não foi conferida visualmente no navegador.

## Decisões e adaptações

| Pedido | O que foi feito | Motivo |
|---|---|---|
| Gerar chaves de sincronização | A chave é o `ProductId`, já existente | Atende a todos os requisitos sem coluna nova nem carga de dados |
| (não previsto) | Coluna `Versão` no arquivo | Sem ela, um arquivo antigo desfaria alterações posteriores |
| Confirmar após a validação | Linhas válidas são gravadas mesmo havendo recusadas, que ficam de fora e aparecem no relatório | As linhas são independentes. A gravação das válidas é tudo ou nada |
| Marca e categoria | Precisam existir | São cadastros do Facilities, que o fornecedor não altera |
| Processamento de grandes volumes | Síncrono, até 5.000 linhas e 5 MB | Suficiente para o porte do catálogo; acima disso, seria o caso de fila e processamento em segundo plano |

## Limites conhecidos

- A imagem do produto não entra no CSV e não é alterada.
- Renomear **e** apagar a chave de uma linha cadastra um produto novo, porque nada mais liga a linha ao original.
- Trocar os nomes de dois produtos entre si na mesma importação é recusado; faça em duas.
- No Excel, uma descrição que começa com `-` ou `=` aparece com um apóstrofo à frente. Ele é retirado na importação.
- O Excel precisa salvar como CSV. A opção **CSV UTF-8** preserva qualquer caractere.
- O histórico de importações não tem prazo de retenção.

## Para colocar em uso

1. Em cada ambiente, aplicar a migration `ImportacaoDeProdutos` (`dotnet ef database update`).
2. Reiniciar a API.
3. Conferir a tela em **Produtos → Importar e exportar**.
