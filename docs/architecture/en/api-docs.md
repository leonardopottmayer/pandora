[← Back to index](../../README.md) · Related: [API keys](../../modules/identity/en/api-keys.md), [How Pandora is wired to Tars](tars-wiring.md)

# API documentation (OpenAPI)

> **Status:** design approved (2026-12-06), nothing built yet. Project P2 of the MCP track: after
> [API keys](../../modules/identity/en/api-keys.md) (P1), before the MCP server (P4).

## 1. Goal

A reference of the REST API that someone can trust and try: a script, an integration or an agent
skill (P5) reads it, picks an endpoint and calls it with an API key. Today the reference exists only
in Development, does not know about `X-Api-Key` and describes no response at all.

## 2. What exists today

- Swashbuckle 10 generates `swagger.json`; the Swagger UI is served at the backend root, **only in
  Development**.
- The document declares the Bearer (JWT) scheme only.
- The 377 actions of the 57 controllers return `IActionResult` with no `[ProducesResponseType]`, so the
  document has routes and request bodies but no response bodies, and not the envelope.
- Operations have no `operationId` and are grouped by controller.

## 3. Decisions

| # | Decision | Chosen |
|---|---|---|
| 1 | Where the reference is served | **Every environment**, under `/api/docs`. It describes the API, holds no data; every endpoint still needs a session or a key. |
| 2 | How responses get documented | **A script adds the response type to every action**, reading the result type of the command or query the action sends; one commit per module. |
| 3 | Generator | **`Microsoft.AspNetCore.OpenApi`** (built into .NET) replaces the Swashbuckle generator. |
| — | Screens | **Swagger UI and Scalar together**, both reading the same document. |
| — | What goes to Tars | **The envelope responses** (§5.3): Tars owns the envelope and the error-to-status map, so it also documents them. Everything else is Pandora's. |

## 4. Routes

| Route | What |
|---|---|
| `/api/docs/openapi/v1.json` | The OpenAPI document of version 1 |
| `/api/docs/scalar` | Scalar |
| `/api/docs/swagger` | Swagger UI |
| `/api/docs` | Redirects to `/api/docs/scalar` |

All anonymous. Everything sits under `/api/`, which nginx already proxies to the backend and Vite
proxies in development, so no proxy change is needed. They pass through the global `/api` rate limit
like any request.

## 5. The document

### 5.1 Generator and versions

`AddOpenApi("v1")` with a filter that keeps the operations whose API-versioning group is `v1`
(`ApiDescription.GroupName`). A future version adds one more `AddOpenApi("v2")`. The packages
`Swashbuckle.AspNetCore` and the `Microsoft.OpenApi` pin go; `Swashbuckle.AspNetCore.SwaggerUI` (the
screen only) and `Scalar.AspNetCore` come in. `ConfigureSwaggerOptions` is replaced by the transformers
below, in the Host.

### 5.2 Security schemes

Two schemes, and every operation that requires authentication lists both as alternatives:

- `Bearer` — HTTP bearer, JWT (the browser session).
- `ApiKey` — API key in the `X-Api-Key` header ([API keys](../../modules/identity/en/api-keys.md)).

Anonymous operations (`[AllowAnonymous]`: sign-in, sign-up and the like) list none. Session-only
operations (`SessionAuthorization.Scheme`, such as key management) list only `Bearer`, so the reference
does not promise a key works there.

### 5.3 Responses

Success bodies use the Tars envelope `HttpResponse<T>` (`success`, `data`, `traceId`); errors use
`HttpErrorResponse` (`success`, `errorCode`, `errorMessage`, `fieldErrors`, `traceId`).

- **Success**, per action: `[ProducesEnvelope<TDto>]`, where `TDto` is the result type of the command
  or query the action sends. It is a `ProducesResponseTypeAttribute` for `HttpResponse<TDto>` with
  status 200, so ApiExplorer (and any generator) sees it with no extra wiring.
- **Errors**, by an operation transformer, not per action: every status code the registered
  `IHttpErrorMapper` produces (`400`, `401`, `403`, `404`, `409`, `422`, `500` with the default mapper)
  on every operation, all with `HttpErrorResponse`. A custom mapper changes the list by itself. Pandora
  adds `429` (its rate limiter, not Tars) with its own small transformer. Listing an error an action
  never returns is harmless; missing one is what the reference must avoid.

**In Tars** (published before D1, like the API key bound was for P1):

| Piece | Package | Why there |
|---|---|---|
| `ProducesEnvelopeAttribute<T>` | `Pottmayer.Tars.Web.Http.AspNetCore` (next to `ToActionResult`) | Only needs MVC; any Tars app that returns the envelope uses it |
| `AddTarsEnvelopeErrors()` on `OpenApiOptions` (the error transformer and the `HttpErrorResponse` schema) | new `Pottmayer.Tars.Web.Http.OpenApi` | Depends on `Microsoft.AspNetCore.OpenApi`, which apps without OpenAPI should not pull |
- Actions that do not return the envelope (file downloads, streams) declare their real content type by
  hand; the script lists them instead of guessing.

### 5.4 Names and grouping

- **Tag** = the module (`Finances`, `Notes`, …), read from the controller's namespace
  (`Pottmayer.Pandora.Modules.<Module>.…`); the Host's own controllers get `Platform`.
- **operationId** = `<module>.<controller>.<action>` in camelCase, without `Controller`/`Async`
  (`goals.goals.create`). Stable across builds; a duplicate fails the integration test.

### 5.5 What stays out

- Text descriptions per operation: there are no XML comments on the actions, and writing 377 is not
  part of P2. The command and query summaries may feed them later.
- Anything MCP (P4).

## 6. The response script

A one-off script (kept in `backend/tools/`, not shipped) that, per controller action:

1. Finds the `new <Name>Query(`/`new <Name>Command(` the action sends.
2. Finds that type in the module's `Application` project and reads `TOut` from its
   `QueryBase<TIn, TOut>` / `CommandBase<TIn, TOut>`.
3. Adds `[ProducesEnvelope<TOut>]` above the action, with the usings it needs.
4. Prints every action it could not resolve; those are done by hand in the same commit.

It runs module by module, one commit each, so each diff can be reviewed.

## 7. Frontend

Account › API keys gets a "API documentation" link (opens `/api/docs` in a new tab), so whoever has a
key finds where to use it. No other screen changes.

## 8. Steps

| Step | What | Done when |
|---|---|---|
| **T1** | Tars: `ProducesEnvelopeAttribute<T>`, `AddTarsEnvelopeErrors()` with tests and docs; PR, then the release bot publishes it | The published version is on the GitHub Packages feed |
| **D1** | Generator switch, routes, security schemes, error responses (Tars version from T1), tags and operationIds; the link on Account › API keys | Both screens open in staging; "Try it" with an API key returns 200 |
| **D2** | Success responses, module by module, with the script | Every operation has a 2xx schema (the integration test enforces it) |
| **D3** | Docs: this file's status, the architecture index, Tars wiring | — |

## 9. Tests

Integration tests on the real host:

- `/api/docs/openapi/v1.json` answers 200 anonymously; `/api/docs/scalar` and `/api/docs/swagger`
  answer 200; `/api/docs` redirects.
- The document declares the `Bearer` and `ApiKey` schemes; a session-only operation lists only `Bearer`.
- Every operation has a unique `operationId` and a tag.
- After D2: every operation has a 2xx response with a schema, except a short explicit allowlist (file
  downloads, streams). A new endpoint without its response type fails the build's tests.
