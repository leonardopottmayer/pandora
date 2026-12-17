[← Voltar ao índice](../../README.md) · Relacionados: [Chaves de API](../../modules/identity/pt-BR/api-keys.md), [Como o Pandora está ligado ao Tars](tars-wiring.md)

# Documentação da API (OpenAPI)

> **Status:** construído (2026-12-06) sobre o Tars 0.9.0. Projeto P2 da trilha do MCP: depois das
> [Chaves de API](../../modules/identity/pt-BR/api-keys.md) (P1), antes do servidor MCP (P4). Conferido
> no staging: "Testar" com uma chave de API devolve 200.

## 1. Objetivo

Uma referência da API REST confiável e testável: um script, uma integração ou uma skill de agente (P5)
lê, escolhe um endpoint e chama com uma chave de API. Antes da P2 a referência só existia em Development, não
conhecia a `X-Api-Key` e não descrevia nenhuma resposta.

## 2. O que existia antes

- O Swashbuckle 10 gera o `swagger.json`; a Swagger UI fica na raiz do backend, **só em Development**.
- O documento declara só o esquema Bearer (JWT).
- As 377 ações dos 57 controllers retornam `IActionResult` sem `[ProducesResponseType]`: o documento
  tem rotas e corpos de requisição, mas nenhum corpo de resposta, nem o envelope.
- As operações não têm `operationId` e são agrupadas por controller.

## 3. Decisões

| # | Decisão | Escolha |
|---|---|---|
| 1 | Onde a referência fica | **Em todos os ambientes**, em `/api/docs`. Descreve a API, não tem dados; todo endpoint continua exigindo sessão ou chave. |
| 2 | Como documentar as respostas | **Um script coloca o tipo de resposta em cada ação**, lendo o tipo de retorno do comando ou query que a ação envia; um commit por módulo. |
| 3 | Gerador | **`Microsoft.AspNetCore.OpenApi`** (nativo do .NET) substitui o gerador do Swashbuckle. |
| — | Telas | **Swagger UI e Scalar juntos**, os dois lendo o mesmo documento. |
| — | O que vai para o Tars | **As respostas do envelope** (§5.3): o Tars é dono do envelope e do mapa de erro para status, então ele também os documenta. O resto é do Pandora. |

## 4. Rotas

| Rota | O quê |
|---|---|
| `/api/docs/openapi/v1.json` | O documento OpenAPI da versão 1 |
| `/api/docs/scalar/` | Scalar (só responde com a barra no final) |
| `/api/docs/swagger` | Swagger UI |
| `/api/docs` | Redireciona para `/api/docs/scalar/` |
| `/api/docs/asyncapi.json` | O documento AsyncAPI 3.0 dos eventos de integração ([Messaging](messaging.md#documento-dos-eventos)) |

Todas anônimas. Tudo fica sob `/api/`, que o nginx já encaminha ao backend e o Vite encaminha em
desenvolvimento, então o proxy não muda. Contam no limite `api` como qualquer requisição.

O documento não declara `servers`, então as duas telas chamam a origem de onde são servidas. O gerador
escreveria o host da requisição, e o nginx o repassa sem a porta (o staging recebia `http://localhost/`
em vez de `:8731`).

## 5. O documento

### 5.1 Gerador e versões

`AddOpenApi("v1")` com um filtro que mantém as operações cujo grupo de versionamento é `v1`
(`ApiDescription.GroupName`). Uma versão futura soma um `AddOpenApi("v2")`. Saem o pacote
`Swashbuckle.AspNetCore` e o pin do `Microsoft.OpenApi`; entram `Swashbuckle.AspNetCore.SwaggerUI` (só a
tela) e `Scalar.AspNetCore`. O `ConfigureSwaggerOptions` dá lugar aos transformers abaixo, no Host.

### 5.2 Esquemas de segurança

Dois esquemas, e toda operação que exige autenticação lista os dois como alternativas:

- `Bearer` — HTTP bearer, JWT (a sessão do navegador).
- `ApiKey` — chave de API no cabeçalho `X-Api-Key` ([Chaves de API](../../modules/identity/pt-BR/api-keys.md)).

Operações anônimas (`[AllowAnonymous]`: login, cadastro e afins) não listam nenhum. Operações só de
sessão (`SessionAuthorization.Scheme`, como a gestão de chaves) listam só `Bearer`, para a referência
não prometer que uma chave funciona ali.

### 5.3 Respostas

Corpos de sucesso usam o envelope do Tars `HttpResponse<T>` (`success`, `data`, `traceId`), ligado por
`Tars:Web:Http:UseEnvelope`; erros são Problem Details da RFC 9457, `HttpProblem` (`type`, `title`,
`status`, `detail`, `code`, `errors` com um JSON Pointer por campo, `traceId`), como
`application/problem+json`. Validação responde 400 e regra de negócio 422. Os corpos seguem as convenções
de JSON do Tars (`AddTarsJsonConventions`): um `decimal` ou um `long` é uma string (`"149.90"`), então
nenhum dígito se perde. As tools do MCP continuam escrevendo esses valores como números JSON, que é o
que um agente lê melhor.

- **Sucesso**, por ação: `[ProducesEnvelope<TDto>]`, onde `TDto` é o tipo de retorno do comando ou
  query que a ação envia. É um `ProducesResponseTypeAttribute` para `HttpResponse<TDto>` com status 200,
  então o ApiExplorer (e qualquer gerador) o enxerga sem configuração extra.
- **Erros**, por um transformer de operação, não por ação: todo status que o `IHttpErrorMapper`
  registrado produz (`400`, `401`, `403`, `404`, `409`, `422`, `500` com o mapa padrão) em toda
  operação, todos com `HttpProblem`. Um mapa customizado muda a lista sozinho. O Pandora soma o
  `429` (do rate limiter do Tars, que responde fora do mapa de erros) com um transformer próprio pequeno. Listar um erro que a ação
  nunca devolve não faz mal; faltar um é o que a referência precisa evitar.

**No Tars** (publicado antes da D1, como a trava das chaves foi na P1):

| Peça | Pacote | Por que ali |
|---|---|---|
| `ProducesEnvelopeAttribute<T>` | `Pottmayer.Tars.Web.Http.AspNetCore` (ao lado do `ToActionResult`) | Só precisa do MVC; qualquer app Tars que devolve o envelope usa |
| `AddTarsEnvelopeErrors()` no `OpenApiOptions` (o transformer de erros e o schema `HttpProblem`) | novo `Pottmayer.Tars.Web.Http.OpenApi` | Depende do `Microsoft.AspNetCore.OpenApi`, que apps sem OpenAPI não deveriam puxar |
- Ações que não devolvem o envelope declaram a resposta real à mão; o script lista essas em vez de
  adivinhar. Downloads de arquivo (anexos, mídias, miniaturas) declaram
  `[ProducesResponseType<Stream>(200, "application/octet-stream")]`, os streams de eventos do Assistant
  `[ProducesResponseType<string>(200, "text/event-stream")]`, e o callback OAuth o seu `302`.

### 5.4 Nomes e agrupamento

- **Tag** = o módulo (`Finances`, `Notes`, …), lida do namespace do controller
  (`Pottmayer.Pandora.Modules.<Module>.…`); os controllers do próprio Host ficam com `Platform`.
- **operationId** = `<módulo>.<controller>.<ação>` em camelCase, sem `Controller`/`Async`
  (`goals.goals.create`). Estável entre builds; um repetido falha o teste de integração.
- **Ids de schema** = o nome do tipo, como o gerador faz, exceto quando mais de um módulo declara um
  tipo com esse nome: aí o módulo vai na frente (`NotesTagDto`, `FinancesTagDto`), também dentro de ids
  genéricos (`HttpResponseOfIReadOnlyListOfNotesTagDto`). Sem isso os dois módulos dividiam um schema
  (`SchemaIds` no Host).

### 5.5 O que fica de fora

- Descrição em texto por operação: as ações não têm comentários XML, e escrever 377 não é parte da P2.
  Os summaries dos comandos e queries podem alimentar isso depois.
- Qualquer coisa de MCP (P4).

## 6. O script de respostas

Um script avulso, `backend/tools/add-response-types.cs` (um app C# de arquivo único com Roslyn, fora
do que vai para produção), rodado por módulo:

```
dotnet run backend/tools/add-response-types.cs -- <Módulo> [--dry-run]
```

Para cada ação de controller, ele:

1. Acha o `new <Nome>Query(`/`new <Nome>Command(` que a ação envia: direto, por variáveis locais ou por
   um método privado do mesmo controller (`=> ChangeAsync(...)`).
2. Acha esse tipo no projeto `Application` do módulo e lê o `TOut` do seu
   `QueryBase<TIn, TOut>` / `CommandBase<TIn, TOut>`.
3. Coloca `[ProducesEnvelope<TOut>]` acima da ação, com os usings necessários.
4. Lista toda ação que não conseguiu resolver; essas são feitas à mão no mesmo commit.

Ele também passa o projeto Presentation do módulo para a versão do `Web.Http` do Tars que traz o
atributo. Rodou módulo a módulo, um commit cada: 365 das 374 ações resolvidas, as outras 9 são os
downloads, streams e o callback acima. Uma ação nova coloca o atributo à mão (ou roda o script de
novo); o teste da §9 pega o que faltar.

## 7. Frontend

Conta › Chaves de API ganha um link "Documentação da API" (abre `/api/docs` numa nova aba), para quem
tem uma chave achar onde usá-la. Nenhuma outra tela muda.

## 8. Etapas

| Etapa | O quê | Pronto quando | Status |
|---|---|---|---|
| **T1** | Tars: `ProducesEnvelopeAttribute<T>`, `AddTarsEnvelopeErrors()` com testes e docs; PR, depois o robô de release publica | A versão publicada está no feed do GitHub Packages | Feita: Tars 0.9.0 |
| **D1** | Troca do gerador, rotas, esquemas de segurança, respostas de erro (versão do Tars da T1), tags e operationIds; o link em Conta › Chaves de API | As duas telas abrem no staging; "Testar" com uma chave de API devolve 200 | Feita: conferida no staging |
| **D2** | Respostas de sucesso, módulo a módulo, com o script | Toda operação tem um schema 2xx (o teste de integração garante) | Feita |
| **D3** | Docs: status deste arquivo, índice de arquitetura, ligação com o Tars | — | Feita |

## 9. Testes

Testes de integração no host real:

- `/api/docs/openapi/v1.json` responde 200 sem autenticação; `/api/docs/scalar` e `/api/docs/swagger`
  respondem 200; `/api/docs` redireciona.
- O documento declara os esquemas `Bearer` e `ApiKey`; uma operação só de sessão lista só `Bearer`.
- Toda operação tem `operationId` único e uma tag.
- Toda operação tem uma resposta 2xx com schema, exceto uma lista explícita e curta (hoje só o callback
  OAuth, um redirect). Um endpoint novo sem o tipo de resposta falha os testes.
- O `TagDto` de cada um dos dois módulos ganha o seu próprio schema.
