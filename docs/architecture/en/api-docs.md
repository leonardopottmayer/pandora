[← Back to index](../../README.md) · Related: [API keys](../../modules/identity/en/api-keys.md), [How Pandora is wired to Tars](tars-wiring.md)

# API documentation (OpenAPI)

> **Status:** built (2026-12-06) on Tars 0.9.0. Project P2 of the MCP track: after
> [API keys](../../modules/identity/en/api-keys.md) (P1), before the MCP server (P4). Checked in staging:
> "Try it" with an API key returns 200.

## 1. Goal

A reference of the REST API that someone can trust and try: a script, an integration or an agent
skill (P5) reads it, picks an endpoint and calls it with an API key. Before P2 the reference existed only
in Development, did not know about `X-Api-Key` and described no response at all.

## 2. What existed before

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
| `/api/docs/scalar/` | Scalar (it answers only with the trailing slash) |
| `/api/docs/swagger` | Swagger UI |
| `/api/docs` | Redirects to `/api/docs/scalar/` |
| `/api/docs/asyncapi.json` | The AsyncAPI 3.0 document of the integration events ([Messaging](messaging.md#events-document)) |

All anonymous. Everything sits under `/api/`, which nginx already proxies to the backend and Vite
proxies in development, so no proxy change is needed. They count against the `api` rate limit
like any request.

The document declares no `servers`, so both screens call the origin they are served from. The
generator would write the request's host, and nginx passes it without the port (staging got
`http://localhost/` instead of `:8731`).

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

Success bodies use the Tars envelope `HttpResponse<T>` (`success`, `data`, `traceId`), turned on with
`Tars:Web:Http:UseEnvelope`; errors are RFC 9457 Problem Details, `HttpProblem` (`type`, `title`,
`status`, `detail`, `code`, `errors` with a JSON Pointer per field, `traceId`), as
`application/problem+json`. Validation answers 400 and a business rule 422. Bodies follow the Tars JSON
conventions (`AddTarsJsonConventions`): a `decimal` or a `long` is a string (`"149.90"`), so no digit is
lost. The MCP tools keep writing them as JSON numbers, which is what an agent reads best.

- **Success**, per action: `[ProducesEnvelope<TDto>]`, where `TDto` is the result type of the command
  or query the action sends. It is a `ProducesResponseTypeAttribute` for `HttpResponse<TDto>` with
  status 200, so ApiExplorer (and any generator) sees it with no extra wiring.
- **Errors**, by an operation transformer, not per action: every status code the registered
  `IHttpErrorMapper` produces (`400`, `401`, `403`, `404`, `409`, `422`, `500` with the default mapper)
  on every operation, all with `HttpProblem`. A custom mapper changes the list by itself. Pandora
  adds `429` (the Tars rate limiter, which answers outside the error mapper) with its own small transformer. Listing an error an action
  never returns is harmless; missing one is what the reference must avoid.

**In Tars** (published before D1, like the API key bound was for P1):

| Piece | Package | Why there |
|---|---|---|
| `ProducesEnvelopeAttribute<T>` | `Pottmayer.Tars.Web.Http.AspNetCore` (next to `ToActionResult`) | Only needs MVC; any Tars app that returns the envelope uses it |
| `AddTarsEnvelopeErrors()` on `OpenApiOptions` (the error transformer and the `HttpProblem` schema) | new `Pottmayer.Tars.Web.Http.OpenApi` | Depends on `Microsoft.AspNetCore.OpenApi`, which apps without OpenAPI should not pull |
- Actions that do not return the envelope declare their real response by hand; the script lists them
  instead of guessing. File downloads (attachments, media, thumbnails) declare
  `[ProducesResponseType<Stream>(200, "application/octet-stream")]`, the Assistant's event streams
  `[ProducesResponseType<string>(200, "text/event-stream")]`, and the OAuth callback its `302`.

### 5.4 Names and grouping

- **Tag** = the module (`Finances`, `Notes`, …), read from the controller's namespace
  (`Pottmayer.Pandora.Modules.<Module>.…`); the Host's own controllers get `Platform`.
- **operationId** = `<module>.<controller>.<action>` in camelCase, without `Controller`/`Async`
  (`goals.goals.create`). Stable across builds; a duplicate fails the integration test.
- **Schema ids** = the type name, as the generator does, except when more than one module declares a
  type with that name: then the module goes in front (`NotesTagDto`, `FinancesTagDto`), also inside
  generic ids (`HttpResponseOfIReadOnlyListOfNotesTagDto`). Without it the two modules shared one
  schema (`SchemaIds` in the Host).

### 5.5 What stays out

- Text descriptions per operation: there are no XML comments on the actions, and writing 377 is not
  part of P2. The command and query summaries may feed them later.
- Anything MCP (P4).

## 6. The response script

A one-off script, `backend/tools/add-response-types.cs` (a file-based C# app on Roslyn, not shipped),
run per module:

```
dotnet run backend/tools/add-response-types.cs -- <Module> [--dry-run]
```

Per controller action, it:

1. Finds the `new <Name>Query(`/`new <Name>Command(` the action sends: directly, through locals, or
   through a private helper of the same controller (`=> ChangeAsync(...)`).
2. Finds that type in the module's `Application` project and reads `TOut` from its
   `QueryBase<TIn, TOut>` / `CommandBase<TIn, TOut>`.
3. Adds `[ProducesEnvelope<TOut>]` above the action, with the usings it needs.
4. Prints every action it could not resolve; those are done by hand in the same commit.

It also moves the module's Presentation project to the Tars `Web.Http` version that ships the
attribute. It ran module by module, one commit each: 365 of the 374 actions resolved, the other 9 are
the downloads, streams and callback above. A new action adds its attribute by hand (or by running the
script again); the test in §9 catches a missing one.

## 7. Frontend

Account › API keys gets a "API documentation" link (opens `/api/docs` in a new tab), so whoever has a
key finds where to use it. No other screen changes.

## 8. Steps

| Step | What | Done when | Status |
|---|---|---|---|
| **T1** | Tars: `ProducesEnvelopeAttribute<T>`, `AddTarsEnvelopeErrors()` with tests and docs; PR, then the release bot publishes it | The published version is on the GitHub Packages feed | Done: Tars 0.9.0 |
| **D1** | Generator switch, routes, security schemes, error responses (Tars version from T1), tags and operationIds; the link on Account › API keys | Both screens open in staging; "Try it" with an API key returns 200 | Done: checked in staging |
| **D2** | Success responses, module by module, with the script | Every operation has a 2xx schema (the integration test enforces it) | Done |
| **D3** | Docs: this file's status, the architecture index, Tars wiring | — | Done |

## 9. Tests

Integration tests on the real host:

- `/api/docs/openapi/v1.json` answers 200 anonymously; `/api/docs/scalar` and `/api/docs/swagger`
  answer 200; `/api/docs` redirects.
- The document declares the `Bearer` and `ApiKey` schemes; a session-only operation lists only `Bearer`.
- Every operation has a unique `operationId` and a tag.
- Every operation has a 2xx response with a schema, except a short explicit allowlist (today only the
  OAuth callback, a redirect). A new endpoint without its response type fails the build's tests.
- The two modules' `TagDto` get different schemas.
