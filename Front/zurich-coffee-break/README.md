# Zurich Coffee Break: frontend

SPA em Angular 22 (componentes standalone, signals, sem zone.js). Visão geral do sistema no [README da raiz](../../README.md); regras de negócio no [CoffeeBreak.md](../../CoffeeBreak.md); convenções no [CLAUDE.md](../../CLAUDE.md).

## Comandos

A API precisa estar no ar (perfil `https`, em `https://localhost:5001`).

```shell
npm install
ng serve                 # https://localhost:4200, com proxy de /api para a API
ng build
ng test --watch=false
```

O certificado do `ng serve` é autoassinado: o navegador pede confirmação no primeiro acesso.

## Organização

| Pasta | Conteúdo |
|---|---|
| `src/app/Pages/no-authenticated` | Login, recuperação de senha e sobre |
| `src/app/Pages/authenticated` | Área interna: uma pasta por tela ou componente compartilhado |
| `src/app/Pages/snackbar` | Desenho das confirmações |
| `src/app/Services` | Chamadas à API, guards e interceptors |

## Componentes compartilhados

| Componente | Uso |
|---|---|
| `split-button` | **Salvar** com **Salvar e fechar** no menu |
| `menu-button` | Menu de ações (o **Mais** do pedido) |
| `confirm-dialog` | Confirmações |
| `reason-dialog` | Justificativa obrigatória ou texto opcional (aprovação e recebimento), com contador de caracteres |
| `shell` | Menu lateral (com a conta no rodapé), que recolhe para só ícones; os ícones ficam em `shell/menu-icon.ts` |
| `Services/theme.ts` | Tema claro ou escuro |
| `src/styles.css` | Paleta dos dois temas (`--cor-*`) |
| `src/tabela.css` | Visual das tabelas, etiquetas, iniciais e ícones das ações (adaptado do PowerApps UI, MIT) |
| `initials.ts` | Pipe das iniciais ao lado de nomes de pessoas |
| `record-url.ts` | Rotas `/x`, `/x/new` e `/x/:id` sem recriar a listagem |
| `catalog` | Tela única dos cadastros, configurada em `catalog-config.ts` |
| `catalog/decimal-field` | Valor decimal com vírgula |
| `catalog/product-image` | Envio, troca e remoção da imagem do produto |
| `page-size` | Registros por página nas listagens (10, 20, 50, 100) |
| `phone-field` | Celular com país, código e máscara (`intl-tel-input`) |
| `cpf-field` | CPF com máscara e conferência dos verificadores (mesma regra da API) |
| `birth-date.ts` | Validador da data de nascimento |
| `profile` | **Meu perfil** (`/profile`), aberto pelo nome no rodapé do menu |
| `users/user-history` | Aba **Histórico de Alterações**: comparação entre versões e lista das alterações |
| `orders/masked-field` | Data e hora com máscara |
| `orders/order-steps` | Etapas do fluxo na tela do pedido |
| `Services/snackbar.ts` | Confirmação de ação concluída |

## Usuários

- `/users/:id` tem as abas **Dados** e **Histórico de Alterações**; o cadastro novo não tem abas. O formulário continua montado (só oculto) ao trocar de aba, para não perder o que foi digitado.
- O e-mail fica só para leitura na edição.
- Campo monitorado novo na API precisa de rótulo em `user-history.ts`.

## Regras para telas novas

- Chame a API por URL relativa (`/api/...`): o token CSRF só é enviado assim.
- Os guards organizam a navegação; quem protege os dados é a API.
- Cadastro novo e edição têm endereço próprio; modal só para confirmação, justificativa e itens do pedido.
- Todo título de tela começa com `<app-page-icon />`, o ícone do menu.
- Todo formulário tem **Voltar** à direita do título.
- Nas tabelas, as ações vão na primeira coluna: cada botão em `.acoes` precisa do texto, de `title` e de uma classe com ícone (`editar`, `excluir`, `abrir`, `bloquear`, `enviar`, `cancelar`).
- Use as variáveis de cor em vez de cores soltas; cartões têm borda, sem sombra.
- Toda tela com **Salvar** tem **Salvar e fechar**; toda listagem tem **Atualizar**.
- Sucesso vai para o Snackbar; erro fica na tela, em `.aviso`.
- Botões que dependem de permissão seguem o que a API informa.
