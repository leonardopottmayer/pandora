# Chaves de API

[← Voltar ao índice](README.md) · Relacionados: [Dispositivos](devices.md), [Autenticação](authentication.md), [Plano do Admin](../../admin/pt-BR/product-plan.md)
· 🇺🇸 [English version](../en/api-keys.md)

> **Status:** desenho aprovado (2026-12-05); K1 (backend), K2 (tela, `/account/api-keys`) e K3 (Admin › Chaves de API, `/admin/api-keys`) prontas — §11.

---

## 1. O que é

Uma **chave de API** permite que algo que não seja a sessão do navegador chame o Pandora **em nome do
usuário**: um agente de IA pelo [servidor MCP](../../../architecture/pt-BR/mcp-server.md), um script ou integração chamando a API REST, um cliente
OData e o Pandora Desktop. Todos usam o **mesmo tipo de chave**, gerenciado em **uma tela só**.

Uma chave:

- pertence a um usuário e age **como** ele (todo módulo continua filtrando por `UserId`);
- tem **no máximo as permissões do dono**: todas, acompanhando o dono, ou uma parte escolhida;
- pode expirar, ser revogada ou trocada a qualquer momento, e aparece **uma vez só**;
- deixa registrada **cada requisição** que faz.

Os [dispositivos](devices.md) viram um tipo de chave: parear o Pandora Desktop cria uma chave do tipo
`desktop`.

### O que não é

- **Não é OAuth.** Conectar o claude.ai ou o ChatGPT por uma tela de consentimento OAuth é um projeto
  posterior; quando vier, cada app aprovado vira uma chave do tipo `app` nesta mesma tela.
- **Não dá acesso a dados de outra pessoa.** Uma chave nunca amplia o que o dono enxerga.
- **Não limita a frente de uso.** Uma chave não é "só MCP" ou "só REST": as permissões dela decidem o
  que ela faz, onde quer que seja usada.

---

## 2. Princípios

1. **Uma chave, todas as frentes.** MCP, REST, OData e Desktop autenticam do mesmo jeito: `X-Api-Key`.
2. **Nunca mais que o dono.** As permissões efetivas de uma requisição feita com chave =
   permissões efetivas do dono **∩** permissões da chave. Não dá para dar à chave uma permissão que o
   dono não tem, e ela perde uma permissão no instante em que o dono perde.
3. **Mesmo ponto de checagem.** As chaves passam pelo portão de autorização que já existe (feature flag
   → permissão). Nenhum endpoint precisa de atributo específico para chave.
4. **Segurança da conta fica com a sessão.** O que muda como o usuário entra, ou gerencia chaves, recusa
   chave (§5.3). Uma chave vazada não consegue trancar o dono para fora nem criar outras chaves.
5. **Só hashes são guardados.** O texto da chave existe só na resposta que a cria ou troca.
6. **Tudo fica registrado.** Cada requisição feita com chave é registrada, e o registro é mantido.

---

## 3. Vocabulário

| Termo | Significado |
|---|---|
| **Chave** | Uma linha em `idt010_api_key` mais o segredo (`pdk_…`). |
| **Tipo** | Para que serve: `agent` (MCP, ferramentas de IA), `integration` (scripts, outros sistemas, OData), `desktop` (criada pelo pareamento), `app` (reservado para o OAuth). É só um rótulo para a tela e o histórico; nunca muda o que a chave pode fazer. |
| **Acesso** | `full`: acompanha as permissões do dono, as de hoje e as futuras. `listed`: só as permissões da lista da chave. |
| **Permissões efetivas** | O que uma requisição feita com a chave pode fazer (§5.1). |
| **Histórico de uso** | Uma linha por requisição feita com chave (`idt011_api_key_request`). |

---

## 4. A chave

- Formato: `pdk_` + 32 bytes aleatórios em base64url. O prefixo é o mesmo das chaves de dispositivo,
  então as instalações do Desktop continuam funcionando depois da mudança para a `idt010` (§9).
- Guardado: o SHA-256 da chave inteira (`key_hash`) e uma **dica** para a tela, com os 8 primeiros e os
  4 últimos caracteres (`pdk_a1B2…x9Yz`).
- Validade: sem validade, 30 dias, 90 dias, 1 ano ou uma data escolhida. Chave vencida falha com **401**.
- **Trocar** gera um segredo novo e mantém o resto (nome, permissões, histórico). O segredo antigo para
  na hora. É a resposta para "colei a chave onde não devia".
- **Revogar** preenche `revoked_at`; a chave falha na próxima requisição. Chaves revogadas saem da
  lista; as linhas e o histórico ficam.

---

## 5. Autorização

### 5.1 Permissões efetivas

```
acesso = full   → efetivas = permissões efetivas do dono
acesso = listed → efetivas = permissões efetivas do dono ∩ chave.permissions
```

As permissões efetivas do dono são as que o módulo Admin já calcula (papéis ∪ permitidas − negadas,
em cache e invalidadas a cada mudança). Feature flags valem antes das permissões, como na sessão.

Quem aplica é o **limite de chave de API** do tars no `IPermissionChecker` (`AddTarsApiKeyPermissionBound`, `ApiKeyClaims` do tars): quando o principal atual tem a
claim `api_key_id` e a chave é `listed`, o `HasAsync` também exige que a permissão esteja na lista da
chave. Requisições sem chave (sessão, bot do Telegram, jobs em segundo plano) não mudam.

### 5.2 Criar e editar

- Uma chave `listed` só pode receber permissões que o dono tem **naquele momento**; o resto é recusado
  com 422 (`Identity.ApiKeyPermissionNotHeld`).
- Se depois o dono perder uma permissão, ela continua na lista da chave, mas não pode ser usada; a tela
  mostra riscada, com "você não tem mais esta".
- `GET /identity/me` chamado com chave devolve as permissões efetivas **da chave**, para que um agente
  saiba o que pode fazer.

### 5.3 Quais endpoints aceitam chave

A **política padrão aceita sessão ou chave**. A chave alcança qualquer endpoint que as permissões dela
permitam, sem opt-in por endpoint (o opt-in atual do `DeviceAuthorization` deixa de existir).

Ficam **só com sessão** e respondem 401 para chave:

| Área | Endpoints |
|---|---|
| Entrada e tokens | `/identity/auth/*` (refresh, sign-out, troca de senha) |
| Segurança da conta | MFA (`/identity/mfa/*`) |
| As próprias chaves | `/identity/api-keys/*`, pareamento em `/identity/devices` |

Endpoints do Admin aceitam chave quando ela tem a permissão `admin.*`, como qualquer outro. Endpoints
protegidos só por `[Authorize]`, sem permissão (preferências, `/identity/me`), aceitam qualquer chave do
dono. Um endpoint só de sessão declara `SessionAuthorization.Scheme`.

### 5.4 Limite de requisições

Cada chave tem o próprio limite, separado da sessão do dono: as políticas de rate limit contam uma
requisição feita com chave pelo id da chave em vez do usuário. A API REST usa a política `api` (**300
requisições por minuto** por padrão) e o servidor MCP a política `mcp` (**600 por minuto**), as duas em
`Pandora:RateLimiting:Policies`. Acima do limite: **429** com `Retry-After`.

### 5.5 Novas tentativas seguras

Um cliente que pode repetir uma escrita (um script numa conexão instável, um agente) envia o header `Idempotency-Key`
com um valor próprio, como um UUID, em `POST`, `PUT` e `PATCH`. A escrita roda uma vez; uma nova tentativa com a mesma
chave recebe a primeira resposta com `Idempotent-Replayed: true`, por 24 horas. Sem o header nada muda. Ver
[Tars wiring](../../../architecture/pt-BR/tars-wiring.md).

---

## 6. Histórico de uso

Cada requisição autenticada com chave grava uma linha: método, **operação**, status, duração, IP, user
agent e horário. *Operação* é o template da rota (`GET /notes/pages/{id}`) ou, no endpoint do MCP, o
nome da ferramenta (`mcp notes_update_page`). Assim o histórico mostra "o que o agente fez", e não uma
parede de `POST /mcp`.

- Gravado **depois** que a resposta sai (`Response.OnCompleted`), num escopo próprio: o cliente nunca
  espera pela linha do histórico.
- Mantido **para sempre**. A tabela tem índice em `(api_key_id, occurred_at desc)`.
  `ponytail: uma tabela sem partição; particionar por mês ou arquivar linhas antigas quando passar de
  alguns milhões de linhas.`
- O `last_used_at` da chave é atualizado no máximo a cada 5 minutos, como os dispositivos fazem hoje.

---

## 7. Telas

### 7.1 Configurações › Chaves de API (todo usuário)

Uma lista só com todas as chaves do usuário, Desktop incluído.

| Coluna | Conteúdo |
|---|---|
| Nome | o digitado; no Desktop, o nome do computador e o ícone da plataforma |
| Tipo | Agente · Integração · Desktop · App |
| Acesso | "Tudo que eu tenho" ou "N permissões" |
| Último uso | tempo relativo, ou "nunca" |
| Expira | data, "nunca", ou uma tag de aviso nos últimos 7 dias |
| Ações | Uso · Editar · Trocar · Revogar |

**Criar** (modal, como todo formulário do Pandora; construída em Conta › Chaves de API, `/account/api-keys`):

1. Nome e tipo (Agente ou Integração; Desktop só nasce pelo pareamento).
2. Validade.
3. Acesso: **Tudo que eu tenho** (acompanha você) · **Só leitura** (todos os `*.read` que você tem,
   como lista fixa) · **Escolher**: uma árvore *módulo → recurso → ação*, mostrando só o que o usuário
   tem, com checkbox em cada nível.
4. Ao salvar, um modal mostra a chave **uma vez**, com botão de copiar e o aviso de que ela não aparece
   de novo. O projeto do MCP acrescenta aqui os trechos de "como conectar".

**Editar**: nome, validade, acesso e permissões. O segredo não se edita: use Trocar.

**Uso** (drawer): o histórico da chave, do mais novo para o mais antigo, com filtro de
status (todos · erros · negados), paginado com "carregar mais antigas". O filtro de período espera uma necessidade.

A página atual de **Dispositivos** entra nesta tela. O fluxo "Conectar este computador" do Pandora
Desktop continua igual; ele passa a criar uma chave `desktop`.

### 7.2 Admin › Chaves de API

As chaves de todos os usuários: dono, nome, tipo, acesso, último uso, validade. O admin abre o uso de
uma chave e pode revogá-la; ele nunca vê o segredo (nenhum é guardado). Protegido por
`admin.keys.read` e `admin.keys.manage`; cada revogação é auditada na `adm006`.

---

## 8. API

Em `/api/v{n}/identity`, só com sessão:

| Método | Rota | O quê |
|---|---|---|
| GET | `/api-keys` | As chaves ativas do usuário |
| POST | `/api-keys` | `{ name, kind, expiresAt?, access, permissions[] }` → `{ key, secret }` |
| PATCH | `/api-keys/{id}` | nome, validade, acesso, permissões |
| POST | `/api-keys/{id}/rotate` | → `{ key, secret }` |
| DELETE | `/api-keys/{id}` | Revogar |
| GET | `/api-keys/{id}/requests?status&before&limit` | Histórico de uso, paginado por cursor (`before` = o último `occurredAt` visto; `status` = `errors` ou `denied`) |

Em `/api/v{n}/admin`:

| Método | Rota | Permissão |
|---|---|---|
| GET | `/api-keys` | `admin.keys.read` |
| GET | `/api-keys/{id}/requests` | `admin.keys.read` |
| DELETE | `/api-keys/{id}` | `admin.keys.manage` |

As rotas do identity não pedem permissão, como dispositivos e preferências: são só de sessão e cada
usuário cuida das próprias chaves. A chave de outro usuário responde 404 nelas. Permissões novas (K3):
`admin.keys.read`, `admin.keys.manage`.

---

## 9. Modelo de dados

### idt010_api_key

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid | PK, `uuid_generate_v7()` |
| `user_id` | uuid | dono, FK `idt001` |
| `name` | varchar(100) | |
| `kind` | varchar(20) | `agent` · `integration` · `desktop` · `app` (check) |
| `key_hash` | varchar(64) | SHA-256 em hex, único |
| `key_hint` | varchar(20) | `pdk_a1B2…x9Yz` |
| `access` | varchar(10) | `full` · `listed` (check) |
| `permissions` | text[] | vazio quando `full` |
| `expires_at` | timestamptz | null = nunca |
| `last_used_at` | timestamptz | |
| `revoked_at` | timestamptz | |
| `created_at`, `updated_at` | timestamptz | |

Índice: `(user_id) where revoked_at is null`.

### idt011_api_key_request

| Coluna | Tipo | Notas |
|---|---|---|
| `id` | uuid | PK |
| `api_key_id` | uuid | FK `idt010` |
| `user_id` | uuid | desnormalizado para a visão do admin |
| `method` | varchar(10) | |
| `operation` | varchar(200) | template da rota ou `mcp <ferramenta>` |
| `status` | smallint | |
| `duration_ms` | integer | |
| `ip` | varchar(45) | |
| `user_agent` | varchar(300) | truncado |
| `occurred_at` | timestamptz | |

Índice: `(api_key_id, occurred_at desc)`.

### A mudança dos dispositivos

A `idt009_device` fica com o que descreve o computador (nome, plataforma, formato) e ganha
`api_key_id` (FK `idt010`). Só migrations novas, sem editar as existentes:

1. **Release N:** cria `idt010` e `idt011`; para cada dispositivo, insere uma chave `desktop` com o
   mesmo `key_hash`, `last_seen_at → last_used_at`, `revoked_at`, `access = listed` e
   `permissions = {files.roots.read, files.scans.run}` (o que os comandos do agente do Files pedem); preenche `idt009.api_key_id`. As colunas antigas ficam, sem uso,
   para dar para voltar a release.
2. **Release N+1:** remove `idt009.key_hash`, `scopes`, `last_seen_at`, `revoked_at`.

Os endpoints do agente do Files continuam com o `DeviceAuthorization.Policy` (uma chave que pertence a
um dispositivo, já que a configuração do agente é por computador); o que o agente pode fazer ali vem das
permissões da chave, como em qualquer chave. Os escopos de dispositivo e as políticas `device-scope:`
deixam de existir.

---

## 10. Erros

| Caso | Resposta |
|---|---|
| Chave desconhecida, revogada ou vencida | 401 |
| Chave num endpoint só de sessão | 401 |
| Falta permissão (do dono ou da chave) | 403 `authorization.denied` |
| Feature desligada | 404 |
| Acima do limite de requisições | 429 + `Retry-After` |
| Criar/editar com permissão que o dono não tem | 422 `Identity.ApiKeyPermissionNotHeld` |

---

## 11. Fases

| Fase | Escopo | Pronto quando |
|---|---|---|
| **K1** | Backend: `idt010`/`idt011`, o validador lendo a `idt010`, política padrão aceitando chave, lista só-sessão, decorator de permissão, gravação do histórico, limite de requisições, endpoints `/identity/api-keys` e a mudança dos dispositivos (passo 1) | Testes de integração da §12 verdes; um Desktop pareado continua escaneando sem parear de novo |
| **K2** | Frontend: Configurações › Chaves de API (lista, criar, editar, trocar, revogar, uso), Dispositivos incorporado, pareamento do Desktop criando chave `desktop` | Conferido no navegador; uma chave criada na tela chama a API com `curl` |
| **K3** | Admin › Chaves de API + `admin.keys.*` | O admin lista, abre o uso e revoga a chave de outro usuário |
| depois | Remover as colunas antigas da `idt009` (passo 2) | Uma release depois da K1 estar em prod |

---

## 12. Testes que fixam o desenho

- Chave com acesso `full` recebe 200 onde o dono recebe; com `listed`, recebe 403 fora da lista.
- Tirar uma permissão do papel do dono faz a chave receber 403 na hora (invalidação do cache).
- Criar chave com permissão que o dono não tem → 422.
- Chave vencida, revogada ou com segredo trocado → 401; a chave trocada funciona.
- Todo endpoint só-sessão responde 401 para chave.
- Cada requisição com chave grava uma linha de histórico com a operação e o status certos; requisição
  de sessão não grava nada.
- A 301ª requisição REST (601ª no MCP) no minuto → 429.
- Uma chave de dispositivo que existia antes da migration continua autenticando e alcança o agente do
  Files.
- Chave de outro usuário → 404 em `/identity/api-keys/{id}`; a rota do admin enxerga.

---

## 13. Fora do escopo (por enquanto)

- OAuth e apps conectados (projeto próprio; reaproveita `kind = app`).
- Restringir chave por faixa de IP.
- Avisar o dono antes de uma chave vencer.
- Limitar uma chave a uma frente só (só MCP, só REST).
