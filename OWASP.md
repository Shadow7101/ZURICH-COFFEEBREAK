# ESPECIFICAÇÃO TÉCNICA DE SEGURANÇA
# Proteção CSRF para SPA com autenticação baseada em cookies HttpOnly

Versão: 1.0
Status: Especificação de implementação
Prioridade: Segurança obrigatória
Referência principal: OWASP CSRF Prevention Cheat Sheet

---

## 1. OBJETIVO

Implementar proteção contra Cross-Site Request Forgery (CSRF) em uma aplicação SPA (Single Page Application) que utiliza autenticação baseada em cookies HTTP.

A implementação deve impedir que sites externos induzam o navegador de um usuário autenticado a executar operações não autorizadas na aplicação.

A solução deve funcionar sem armazenar tokens de autenticação em:

- localStorage;
- sessionStorage;
- IndexedDB;
- variáveis JavaScript persistentes;
- cookies acessíveis ao JavaScript.

A autenticação deverá utilizar cookies HttpOnly, enquanto a proteção CSRF deverá utilizar mecanismos independentes de validação.

IMPORTANTE:

O token CSRF não é um token de autenticação.

O token CSRF pode ser disponibilizado temporariamente ao JavaScript da aplicação, pois sua finalidade é demonstrar que a requisição foi originada por um cliente autorizado a interagir com a sessão.

O token CSRF não deve permitir autenticação, renovação de sessão ou acesso a recursos por si só.

---

## 2. ARQUITETURA ADOTADA

A arquitetura de referência será:

- Frontend SPA;
- Backend REST;
- Autenticação por sessão;
- Cookie de sessão HttpOnly;
- Sessões armazenadas no backend;
- Proteção CSRF por Synchronizer Token Pattern;
- Validação de Origin;
- Validação de Fetch Metadata;
- Política restritiva de CORS;
- Comunicação HTTPS.

### 2.1 Fluxo geral

1. O usuário acessa a SPA.
2. O frontend solicita a inicialização da proteção CSRF.
3. O backend cria ou recupera um contexto de sessão anônima.
4. O backend gera um token CSRF associado a esse contexto.
5. O frontend recebe o token CSRF.
6. O frontend envia o token nas requisições que alteram estado.
7. O backend valida o token antes de executar a operação.
8. Durante o login, a sessão é regenerada.
9. O token CSRF também é renovado.
10. Após o login, o frontend utiliza o novo token.

O token de autenticação nunca deve ser retornado ao JavaScript.

---

## 3. REQUISITOS OBRIGATÓRIOS

### CSRF-001: Autenticação

O backend DEVE utilizar cookie HttpOnly para identificar a sessão autenticada.

Configuração recomendada:

Set-Cookie: __Host-session=<session-id>; HttpOnly; Secure; SameSite=Lax; Path=/

Requisitos:

- HttpOnly obrigatório;
- Secure obrigatório;
- HTTPS obrigatório;
- Path=/;
- ausência do atributo Domain;
- SameSite explicitamente configurado;
- identificador de sessão criptograficamente imprevisível.

O cookie de sessão NÃO DEVE conter informações sensíveis em texto puro.

A aplicação DEVE preferir identificadores opacos de sessão.

### CSRF-002: Armazenamento

O backend DEVE armazenar o estado da sessão.

Exemplos de armazenamento:

- Redis;
- banco de dados;
- mecanismo seguro de sessões do framework.

A sessão deverá conter, no mínimo:

- identificador interno da sessão;
- identificador do usuário, quando autenticado;
- estado de autenticação;
- referência ao token CSRF;
- data de criação;
- informações de expiração.

O frontend NÃO DEVE armazenar o identificador da sessão.

O navegador gerenciará automaticamente o cookie HttpOnly.

### CSRF-003: Token CSRF

O backend DEVE gerar tokens CSRF utilizando um gerador criptograficamente seguro de números aleatórios.

A implementação deverá utilizar pelo menos 128 bits de entropia.

Recomenda-se gerar 32 bytes aleatórios.

O token deverá:

- ser imprevisível;
- estar associado à sessão;
- ser validado no backend;
- ser renovado após autenticação;
- ser invalidado quando a sessão for encerrada;
- não conter dados pessoais;
- não ser utilizado como credencial de autenticação.

É permitido manter o mesmo token CSRF durante a vida útil da sessão.

Não é obrigatório gerar um novo token a cada requisição.

A rotação por requisição pode prejudicar operações concorrentes e múltiplas abas.

### CSRF-004: Separação entre sessão e CSRF

O identificador da sessão e o token CSRF DEVEM ser valores distintos.

O token CSRF NÃO DEVE ser derivado diretamente do identificador da sessão.

O backend NÃO DEVE aceitar um token CSRF simplesmente porque ele possui um formato válido.

É obrigatório verificar sua associação com a sessão correspondente.

---

## 4. PADRÃO DE PROTEÇÃO

A implementação principal deverá utilizar:

Synchronizer Token Pattern.

Esse padrão deverá ser utilizado porque a arquitetura mantém estado de sessão no servidor.

### 4.1 Geração

Ao inicializar uma sessão, o backend deverá:

1. Criar o contexto de sessão.
2. Gerar um token CSRF aleatório.
3. Associar o token à sessão.
4. Disponibilizar o token ao frontend por um endpoint específico.

### 4.2 Validação

Em uma requisição protegida, o backend deverá:

1. Recuperar a sessão pelo cookie.
2. Verificar a validade da sessão.
3. Recuperar o token CSRF associado.
4. Ler o token enviado no cabeçalho HTTP.
5. Comparar os tokens de forma segura.
6. Rejeitar a requisição se a validação falhar.

Utilizar comparação resistente a ataques de temporização quando aplicável.

O backend NÃO DEVE confiar em tokens enviados pelo cliente sem verificar sua associação à sessão.

---

## 5. ENDPOINT DE INICIALIZAÇÃO CSRF

Implementar:

GET /api/security/csrf

### 5.1 Responsabilidades

O endpoint deverá:

- identificar a sessão existente;
- criar uma sessão anônima quando necessário;
- gerar ou recuperar o token CSRF;
- retornar o token ao frontend;
- impedir cache da resposta.

### 5.2 Resposta

HTTP 200

Content-Type: application/json
Cache-Control: no-store

Exemplo:

{
  "csrfToken": "<token-aleatorio>"
}

O token retornado NÃO representa uma credencial de autenticação.

### 5.3 Restrições

O endpoint deverá:

- aceitar somente origens autorizadas;
- impedir compartilhamento indevido por CORS;
- utilizar HTTPS;
- não expor identificadores de sessão;
- não retornar access tokens;
- não retornar refresh tokens.

Se houver sessão anônima, sua criação deverá respeitar controles contra abuso e fixação de sessão.

O endpoint NÃO DEVE permitir que uma origem não autorizada obtenha tokens associados à sessão de outro usuário.

---

## 6. INICIALIZAÇÃO NO FRONTEND

A SPA deverá solicitar o token CSRF durante sua inicialização.

Exemplo conceitual:

```javascript
let csrfToken = null;

async function initializeCsrf() {
  const response = await fetch('/api/security/csrf', {
    method: 'GET',
    credentials: 'same-origin',
    cache: 'no-store'
  });

  if (!response.ok) {
    throw new Error('Falha ao inicializar proteção CSRF');
  }

  const data = await response.json();

  if (
    typeof data.csrfToken !== 'string' ||
    data.csrfToken.length === 0
  ) {
    throw new Error('Token CSRF inválido');
  }

  csrfToken = data.csrfToken;
}
```

O token deverá permanecer somente em memória.

É PROIBIDO armazená-lo em:

- localStorage;
- sessionStorage;
- IndexedDB;
- URL;
- parâmetros de query string;
- ferramentas de analytics;
- logs de aplicação.

O token deverá ser descartado quando a sessão for encerrada.

IMPORTANTE:

O armazenamento em memória não protege contra JavaScript malicioso executado na mesma origem.

A aplicação também deverá implementar proteção contra XSS.

---

## 7. ENVIO DO TOKEN CSRF

Todas as requisições que alteram estado deverão incluir o cabeçalho:

X-CSRF-Token

Exemplo:

```http
POST /api/clientes
Cookie: __Host-session=<session-id>
X-CSRF-Token: <token-csrf>
Content-Type: application/json
```

O token CSRF deverá ser enviado em cabeçalho HTTP.

Não utilizar query string para transmitir o token.

Não utilizar o identificador da sessão como token CSRF.

---

## 8. MÉTODOS HTTP PROTEGIDOS

A proteção CSRF deverá ser aplicada obrigatoriamente aos métodos:

- POST;
- PUT;
- PATCH;
- DELETE.

Também deverá ser aplicada a qualquer outro método ou endpoint que provoque alteração de estado.

### 8.1 Métodos seguros

GET, HEAD e OPTIONS não devem executar operações que alterem estado.

É proibido implementar operações como:

GET /api/excluir-usuario

GET /api/confirmar-pagamento

GET /api/alterar-senha

GET /api/logout

GET /api/aprovar-transacao

Essas operações deverão utilizar métodos HTTP apropriados e proteção CSRF.

### 8.2 Exceções

Endpoints públicos poderão receber tratamento específico.

Entretanto, endpoints como login, cadastro, recuperação de senha e criação de sessão também deverão ser analisados quanto a CSRF e abuso.

Não presumir que uma operação é segura apenas porque o usuário ainda não está autenticado.

---

## 9. CLIENTE HTTP CENTRALIZADO

Todas as chamadas HTTP da SPA deverão utilizar um cliente centralizado.

Exemplo de implementação:

```javascript
let csrfToken = null;

export function setCsrfToken(token) {
  csrfToken = token;
}

export function clearCsrfToken() {
  csrfToken = null;
}

export async function apiFetch(url, options = {}) {
  const method = (options.method || 'GET').toUpperCase();

  const protectedMethods = [
    'POST',
    'PUT',
    'PATCH',
    'DELETE'
  ];

  const headers = new Headers(options.headers);

  if (protectedMethods.includes(method)) {
    if (!csrfToken) {
      throw new Error('Proteção CSRF não inicializada');
    }

    headers.set('X-CSRF-Token', csrfToken);
  }

  return fetch(url, {
    ...options,
    method,
    headers,
    credentials: 'same-origin'
  });
}
```

Este exemplo pressupõe:

- frontend e API na mesma origem;
- URLs relativas ou previamente validadas;
- token CSRF inicializado;
- ausência de redirecionamentos para origens externas.

A implementação final DEVE impedir que URLs arbitrárias ou redirecionamentos enviem o token CSRF a destinos não autorizados.

O cliente HTTP não deverá permitir que componentes individuais desativem silenciosamente a proteção CSRF.

---

## 10. VALIDAÇÃO NO BACKEND

Criar middleware centralizado para validação CSRF.

O middleware deverá executar antes da lógica de negócio.

### 10.1 Algoritmo

Para cada requisição que altera estado:

1. Verificar se o endpoint exige proteção.
2. Validar a origem da requisição.
3. Aplicar a política de Fetch Metadata.
4. Recuperar o contexto de sessão.
5. Verificar a existência do token CSRF.
6. Recuperar o token esperado.
7. Comparar os tokens.
8. Rejeitar qualquer inconsistência.
9. Permitir o processamento somente após validação.

### 10.2 Pseudocódigo

```text
function validateCsrf(request):

    if request.method is safe:
        return next()

    if endpoint is explicitly exempt:
        return next()

    if not validOrigin(request):
        return HTTP 403

    if not validFetchMetadata(request):
        return HTTP 403

    session = resolveSession(request)

    if session does not exist:
        return HTTP 401 or HTTP 403

    receivedToken = request.header("X-CSRF-Token")

    if receivedToken is missing:
        return HTTP 403

    expectedToken = session.csrfToken

    if expectedToken is missing:
        return HTTP 403

    if not constantTimeCompare(receivedToken, expectedToken):
        return HTTP 403

    return next()
```

Esse pseudocódigo é uma referência de comportamento.

A implementação real deverá considerar os recursos nativos de segurança do framework escolhido.

A autenticação e a autorização deverão continuar sendo verificadas independentemente da proteção CSRF.

---

## 11. VALIDAÇÃO DE ORIGIN

O backend deverá validar a origem das requisições que alteram estado.

Exemplo:

```http
Origin: https://app.exemplo.com
```

A origem deverá ser comparada com uma lista explícita de origens confiáveis.

Exemplo:

```text
ALLOWED_ORIGINS:
  - https://app.exemplo.com
```

### 11.1 Regras

- Comparar esquema, host e porta.
- Não utilizar comparação por substring.
- Não aceitar curingas indiscriminadamente.
- Não confiar automaticamente em subdomínios.
- Não aceitar origem null sem justificativa específica.
- Não aceitar origens externas apenas por pertencerem ao mesmo domínio registrável.

### 11.2 Ausência de Origin

Quando o cabeçalho Origin estiver ausente:

1. Verificar Referer quando apropriado.
2. Validar a origem completa.
3. Aplicar Fetch Metadata, quando disponível.
4. Exigir o token CSRF para operações protegidas.
5. Rejeitar a requisição se as verificações exigidas não puderem ser satisfeitas.

A ausência de Origin NÃO DEVE resultar em autorização automática.

A política deverá ser documentada e testada para os navegadores suportados.

---

## 12. FETCH METADATA

O backend deverá utilizar os cabeçalhos Fetch Metadata como camada adicional de proteção.

Cabeçalho principal:

Sec-Fetch-Site

Valores possíveis:

- same-origin;
- same-site;
- cross-site;
- none.

### 12.1 Política recomendada

Para endpoints que alteram estado:

- same-origin: permitir prosseguir para as demais validações;
- same-site: exigir validação explícita da origem;
- cross-site: rejeitar por padrão;
- none: aplicar validações adicionais e política específica;
- ausente: aplicar validações alternativas, nunca permitir automaticamente.

IMPORTANTE:

Same-site não significa same-origin.

Subdomínios distintos podem pertencer ao mesmo site, mas representar origens diferentes.

### 12.2 Exemplo

```http
Sec-Fetch-Site: cross-site
```

Para uma operação protegida sem exceção autorizada:

```http
HTTP/1.1 403 Forbidden
```

A proteção baseada em Fetch Metadata não substitui a validação do token CSRF nesta arquitetura.

---

## 13. CONFIGURAÇÃO DE COOKIES

### 13.1 Cookie de autenticação

Configuração recomendada:

```http
Set-Cookie: __Host-session=<id>; Path=/; Secure; HttpOnly; SameSite=Lax
```

Requisitos:

- Secure;
- HttpOnly;
- Path=/;
- ausência de Domain;
- SameSite explícito;
- expiração controlada.

### 13.2 SameSite

Preferir:

SameSite=Strict

quando a experiência da aplicação permitir.

Utilizar:

SameSite=Lax

quando houver necessidade legítima de navegação entre sites.

SameSite=None deverá ser utilizado somente quando estritamente necessário e acompanhado de Secure e controles adicionais.

SameSite não deverá ser considerado substituto universal da proteção CSRF.

### 13.3 Prefixo __Host-

O prefixo __Host- exige:

- Secure;
- Path=/;
- ausência de Domain.

Essas condições deverão ser respeitadas.

---

## 14. CORS

A API deverá implementar uma política restritiva de CORS.

### 14.1 Regras obrigatórias

Não utilizar:

```http
Access-Control-Allow-Origin: *
Access-Control-Allow-Credentials: true
```

Essa combinação não deve ser utilizada como configuração de autenticação por cookies.

Para origens distintas explicitamente autorizadas, utilizar origem específica:

```http
Access-Control-Allow-Origin: https://app.exemplo.com
Access-Control-Allow-Credentials: true
Vary: Origin
```

Permitir somente os métodos e cabeçalhos necessários.

O cabeçalho X-CSRF-Token deverá ser permitido apenas para origens autorizadas.

### 14.2 Preflight

Requisições OPTIONS utilizadas como preflight deverão receber tratamento apropriado.

O preflight não deverá exigir sessão autenticada ou token CSRF.

Entretanto, deverá respeitar a política de origens permitidas.

### 14.3 Regra fundamental

CORS não é um mecanismo completo de proteção CSRF.

Uma requisição pode produzir efeitos no servidor mesmo quando o navegador impede a leitura da resposta.

A validação CSRF deverá ocorrer independentemente da configuração de CORS.

---

## 15. LOGIN

O login deverá possuir proteção contra Login CSRF.

### 15.1 Fluxo obrigatório

1. A SPA inicializa um contexto anônimo.
2. Obtém um token CSRF.
3. Envia as credenciais com o token CSRF.
4. O backend valida a proteção CSRF.
5. O backend valida as credenciais.
6. O backend invalida ou substitui a sessão anônima.
7. O backend cria uma nova sessão autenticada.
8. O backend gera um novo token CSRF.
9. O frontend substitui o token antigo pelo novo.

### 15.2 Requisitos

Após autenticação:

- regenerar o identificador de sessão;
- invalidar o contexto anterior;
- renovar o token CSRF;
- não reutilizar o token da sessão anônima;
- não expor access tokens ao frontend.

O backend poderá retornar o novo token CSRF no corpo da resposta de login, desde que a resposta seja restrita à origem autorizada e não seja armazenada em cache.

---

## 16. LOGOUT

O logout deverá ser uma operação protegida.

Endpoint:

POST /api/auth/logout

Requisitos:

- validar CSRF;
- invalidar a sessão no backend;
- invalidar o token CSRF;
- expirar o cookie de sessão;
- limpar o token CSRF em memória no frontend.

Não implementar logout por GET.

Após o logout, o frontend poderá inicializar um novo contexto anônimo para permitir uma futura autenticação.

---

## 17. EXPIRAÇÃO E RENOVAÇÃO

O token CSRF deverá permanecer associado ao ciclo de vida da sessão.

Quando a sessão expirar:

- o token deverá deixar de ser aceito;
- requisições autenticadas deverão ser rejeitadas;
- o frontend deverá tratar a perda de autenticação.

Quando a sessão for regenerada:

- o token CSRF deverá ser renovado;
- o token anterior deverá ser invalidado.

A aplicação deverá definir comportamento seguro para requisições concorrentes durante a renovação.

Não implementar repetição automática ilimitada de operações.

---

## 18. TRATAMENTO DE ERROS

### 18.1 Token ausente

Retornar:

HTTP 403

Exemplo:

```json
{
  "code": "CSRF_TOKEN_MISSING",
  "message": "Falha na validação de segurança."
}
```

### 18.2 Token inválido

Retornar:

HTTP 403

```json
{
  "code": "CSRF_TOKEN_INVALID",
  "message": "Falha na validação de segurança."
}
```

### 18.3 Sessão expirada

Retornar:

HTTP 401

```json
{
  "code": "SESSION_EXPIRED",
  "message": "Sessão expirada."
}
```

### 18.4 Origem não autorizada

Retornar:

HTTP 403

```json
{
  "code": "ORIGIN_NOT_ALLOWED",
  "message": "Requisição não autorizada."
}
```

### 18.5 Comportamento do frontend

O frontend deverá:

- tratar erros de autenticação;
- tratar erros CSRF;
- evitar loops de repetição;
- não repetir operações não idempotentes automaticamente;
- atualizar o token somente por fluxo confiável;
- não registrar tokens em logs.

Em caso de token inválido, a aplicação poderá tentar recuperar o estado de segurança.

Entretanto, não deverá repetir automaticamente uma operação sensível sem garantir que a repetição seja segura.

---

## 19. PROTEÇÃO CONTRA XSS

A proteção CSRF não substitui a proteção contra Cross-Site Scripting.

A aplicação deverá:

- evitar inserção de HTML não confiável;
- utilizar escaping contextual;
- sanitizar HTML quando necessário;
- implementar Content Security Policy adequada;
- evitar eval;
- evitar scripts de terceiros não confiáveis;
- controlar dependências;
- proteger dados sensíveis;
- não registrar tokens em ferramentas de monitoramento.

IMPORTANTE:

Um XSS executado na origem legítima pode realizar requisições autenticadas utilizando os cookies do usuário.

Portanto, HttpOnly e CSRF não eliminam os impactos de XSS.

---

## 20. OPERAÇÕES SENSÍVEIS

Operações críticas deverão possuir proteção adicional.

Exemplos:

- alteração de senha;
- alteração de e-mail;
- exclusão de conta;
- transferência financeira;
- alteração de permissões;
- criação de credenciais;
- alteração de configurações de segurança.

Para essas operações, considerar:

- reautenticação;
- MFA;
- confirmação explícita;
- autorização granular;
- registro de auditoria;
- mecanismos contra repetição.

O token CSRF não deverá ser considerado prova de intenção consciente do usuário.

---

## 21. LOGS E AUDITORIA

Registrar eventos relevantes de segurança.

Exemplos:

- ausência de token CSRF;
- token CSRF inválido;
- origem não autorizada;
- requisição cross-site bloqueada;
- sessão expirada;
- falhas recorrentes de validação.

Os logs poderão conter:

- identificador interno de correlação;
- horário;
- endpoint;
- método HTTP;
- código de erro;
- origem;
- informações técnicas necessárias à investigação.

NÃO registrar:

- token CSRF;
- cookie de sessão;
- identificador bruto da sessão;
- access token;
- refresh token;
- credenciais;
- cabeçalhos sensíveis completos.

Aplicar controles de acesso e retenção aos logs.

---

## 22. TESTES DE SEGURANÇA

A implementação deverá possuir testes automatizados.

### TEST-CSRF-001

Cenário:

POST autenticado sem token CSRF.

Resultado esperado:

HTTP 403.

### TEST-CSRF-002

Cenário:

POST autenticado com token inválido.

Resultado esperado:

HTTP 403.

### TEST-CSRF-003

Cenário:

POST autenticado com token válido.

Resultado esperado:

A requisição prossegue para autenticação, autorização e regras de negócio.

### TEST-CSRF-004

Cenário:

Token CSRF de uma sessão utilizado em outra sessão.

Resultado esperado:

HTTP 403.

### TEST-CSRF-005

Cenário:

Token CSRF utilizado após logout.

Resultado esperado:

Rejeição.

### TEST-CSRF-006

Cenário:

Token CSRF antigo utilizado após regeneração da sessão.

Resultado esperado:

Rejeição.

### TEST-CSRF-007

Cenário:

Requisição com Origin não autorizado.

Resultado esperado:

HTTP 403.

### TEST-CSRF-008

Cenário:

Requisição com Sec-Fetch-Site: cross-site.

Resultado esperado:

HTTP 403 para operações protegidas sem exceção explícita.

### TEST-CSRF-009

Cenário:

Requisição sem Origin.

Resultado esperado:

Aplicação da política de fallback.

A requisição não poderá ser autorizada simplesmente pela ausência do cabeçalho.

### TEST-CSRF-010

Cenário:

Tentativa de alterar estado utilizando GET.

Resultado esperado:

Nenhuma alteração de estado.

### TEST-CSRF-011

Cenário:

Login com token CSRF inválido.

Resultado esperado:

Rejeição da tentativa.

### TEST-CSRF-012

Cenário:

Login bem-sucedido.

Resultado esperado:

- nova sessão;
- novo identificador de sessão;
- novo token CSRF;
- invalidação do contexto anterior.

### TEST-CSRF-013

Cenário:

Duas abas utilizando a mesma sessão.

Resultado esperado:

Operações legítimas deverão funcionar sem invalidação indevida do token.

### TEST-CSRF-014

Cenário:

Requisições concorrentes com token válido.

Resultado esperado:

Não ocorrer rejeição causada exclusivamente por rotação desnecessária do token.

### TEST-CSRF-015

Cenário:

Requisição de origem externa tentando utilizar credenciais.

Resultado esperado:

Aplicação de CORS, Origin, Fetch Metadata e validação CSRF conforme a política definida.

### TEST-CSRF-016

Cenário:

Tentativa de utilizar token CSRF de outro usuário.

Resultado esperado:

HTTP 403.

### TEST-CSRF-017

Cenário:

Logout com token inválido.

Resultado esperado:

A operação protegida deverá ser rejeitada.

### TEST-CSRF-018

Cenário:

Cookie de sessão válido sem token CSRF.

Resultado esperado:

HTTP 403 para operações protegidas.

### TEST-CSRF-019

Cenário:

Token CSRF válido sem sessão correspondente.

Resultado esperado:

Rejeição.

### TEST-CSRF-020

Cenário:

Verificação do armazenamento do navegador.

Resultado esperado:

Nenhum access token, refresh token ou identificador de sessão deverá estar disponível em localStorage, sessionStorage ou IndexedDB.

---

## 23. CRITÉRIOS DE ACEITAÇÃO

A implementação somente será considerada concluída quando:

- [ ] A autenticação utilizar cookie HttpOnly.
- [ ] O cookie utilizar Secure.
- [ ] O cookie utilizar SameSite explícito.
- [ ] O cookie não utilizar Domain quando possuir prefixo __Host-.
- [ ] O frontend não armazenar tokens de autenticação.
- [ ] O backend gerar tokens CSRF criptograficamente seguros.
- [ ] O token CSRF estiver associado à sessão.
- [ ] Todas as operações que alteram estado estiverem protegidas.
- [ ] O login possuir proteção CSRF.
- [ ] O logout possuir proteção CSRF.
- [ ] O token for renovado após autenticação.
- [ ] O token for invalidado após encerramento da sessão.
- [ ] O backend validar Origin.
- [ ] O backend aplicar política de Fetch Metadata.
- [ ] O backend utilizar CORS restritivo.
- [ ] O frontend enviar X-CSRF-Token.
- [ ] O backend rejeitar tokens ausentes.
- [ ] O backend rejeitar tokens inválidos.
- [ ] O backend rejeitar tokens de outras sessões.
- [ ] O sistema impedir alterações de estado por GET.
- [ ] O sistema não registrar tokens em logs.
- [ ] Os testes automatizados estiverem implementados.
- [ ] Os testes de segurança estiverem passando.
- [ ] As exceções de proteção estiverem documentadas.
- [ ] O comportamento em múltiplas abas estiver validado.
- [ ] A aplicação possuir proteção contra XSS.
- [ ] A aplicação utilizar HTTPS em produção.

---

## 24. INSTRUÇÕES OBRIGATÓRIAS PARA A IA IMPLEMENTADORA

A IA responsável pela implementação deverá:

1. Analisar a arquitetura existente antes de modificar o código.
2. Identificar o framework de backend.
3. Identificar o framework de frontend.
4. Identificar o mecanismo atual de autenticação.
5. Identificar como as sessões são armazenadas.
6. Verificar se o framework possui proteção CSRF nativa.
7. Preferir mecanismos nativos, maduros e mantidos.
8. Evitar criar uma implementação criptográfica própria quando houver alternativa confiável.
9. Implementar proteção centralizada.
10. Evitar validações CSRF espalhadas pelos controllers.
11. Garantir que nenhuma operação protegida seja esquecida.
12. Criar testes automatizados.
13. Documentar exceções.
14. Não desabilitar CSRF globalmente.
15. Não utilizar localStorage ou sessionStorage para autenticação.
16. Não expor cookies de sessão ao JavaScript.
17. Não introduzir dependências desnecessárias.
18. Não enfraquecer CORS para resolver problemas de integração.
19. Não desabilitar SameSite indiscriminadamente.
20. Não remover validações de Origin ou Fetch Metadata sem justificativa.
21. Não considerar uma implementação concluída sem testes.
22. Não presumir que CSRF substitui autenticação ou autorização.
23. Não presumir que HttpOnly elimina riscos de XSS.
24. Não modificar o contrato de autenticação sem avaliar impactos.
25. Não criar endpoints públicos desnecessários.

Antes de implementar, a IA deverá apresentar:

- diagnóstico da arquitetura atual;
- estratégia de proteção escolhida;
- componentes que serão modificados;
- fluxo de inicialização;
- fluxo de login;
- fluxo de logout;
- estratégia de testes;
- possíveis incompatibilidades.

Após implementar, deverá apresentar:

- arquivos alterados;
- mecanismos utilizados;
- endpoints protegidos;
- exceções;
- testes executados;
- resultados;
- limitações conhecidas;
- riscos residuais.

---

## 25. DECISÕES DE SEGURANÇA

Para esta especificação, ficam estabelecidas as seguintes decisões:

| Item | Decisão |
|---|---|
| Tipo de aplicação | SPA |
| Autenticação | Cookie HttpOnly |
| Armazenamento de sessão | Backend |
| Armazenamento de JWT no frontend | Proibido |
| localStorage | Proibido para autenticação |
| sessionStorage | Proibido para autenticação |
| Padrão CSRF | Synchronizer Token Pattern |
| Transporte do token CSRF | Cabeçalho X-CSRF-Token |
| Armazenamento do token CSRF | Memória do frontend |
| Validação CSRF | Backend |
| Validação Origin | Obrigatória |
| Fetch Metadata | Camada adicional |
| SameSite | Lax ou Strict |
| HTTPS | Obrigatório |
| CORS | Restritivo |
| Rotação CSRF | Na regeneração da sessão |
| Proteção do login | Obrigatória |
| Proteção do logout | Obrigatória |
| Proteção contra XSS | Obrigatória |
| Testes automatizados | Obrigatórios |

---

## 26. REFERÊNCIAS TÉCNICAS

### OWASP

Cross-Site Request Forgery Prevention Cheat Sheet

https://cheatsheetseries.owasp.org/cheatsheets/Cross-Site_Request_Forgery_Prevention_Cheat_Sheet.html

Session Management Cheat Sheet

https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html

### MDN

Secure Cookie Configuration

https://developer.mozilla.org/en-US/docs/Web/Security/Practical_implementation_guides/Cookies

Sec-Fetch-Site

https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Sec-Fetch-Site

### IETF

RFC 10017 - OAuth 2.0 for Browser-Based Applications

https://www.rfc-editor.org/rfc/rfc10017.html

---

## 27. REGRA FINAL

A aplicação deverá considerar toda requisição que altera estado como potencialmente maliciosa até que as validações necessárias sejam concluídas.

A existência de uma sessão autenticada não é suficiente para autorizar a execução de uma operação.

Para operações protegidas, a requisição deverá satisfazer cumulativamente:

1. Sessão válida.
2. Autenticação válida, quando exigida.
3. Autorização adequada.
4. Token CSRF válido e associado à sessão.
5. Política de origem satisfeita.
6. Política de Fetch Metadata satisfeita.
7. Validações de negócio satisfeitas.

Nenhuma dessas verificações deverá ser substituída pela simples existência de um cookie.

A implementação deverá adotar o princípio de defesa em profundidade.

FIM DA ESPECIFICAÇÃO.