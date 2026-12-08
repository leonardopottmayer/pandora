# Projects J2 — shared contract (base commit 5c6a4d75 on feat/projects-module)

Repo: G:\dev\pandora (you work in your own git worktree of it). Spec: docs/projects/2026-12-06-projects-module/spec.md
(§4.2–4.5 process, §8.1 tables, §8.6–8.7 API/MCP, §11 J2 "done when": a custom type "Spike" with its own states and two
custom fields is created and used). Read CLAUDE.md and docs/architecture/en/coding-standards.md first, and copy the
patterns of the J1 code in backend/src/Modules/Projects (commands, handlers, ProjectAccess, controllers, MCP tools,
tests in backend/tests/Pottmayer.Pandora.Modules.Projects.Tests and backend/tests/Pottmayer.Pandora.IntegrationTests/Modules/Projects).

## Already in the base commit (do not redo)

- Migrations 20261210120000–004: prj004 `description_template`, `hidden_system_fields text[]`; prj006_transition
  (item_type_id, from_state_id, to_state_id, reasons text[]; PK from+to; check from<>to); prj007_field (id, project_id,
  name ≤60 unique per project case-insensitive, type, config jsonb, position, created_at); prj008_item_type_field
  (item_type_id, field_id, is_required, default_value jsonb null, position; PK type+field); prj012 `reason varchar(60)`,
  `custom jsonb default '{}'`.
- Domain shapes (properties only, private ctors — add factories/methods yourself in the files you own): `Transition`,
  `CustomField`, `ItemTypeField`, `FieldType` VO, `SystemFields.Hideable`; `ItemType` has `DescriptionTemplate`,
  `HiddenSystemFields`, `Transitions` (private `_transitions`); `WorkItem` has `Reason`, `Custom` (JSON text),
  `SetReason`, `SetCustom`, `MoveToState(state, tp)`.
- EF configs for all of the above; `ItemTypeRepository.ListForProjectAsync` includes states and transitions.
  `ICustomFieldRepository` (ListForProjectAsync, ListTypeFieldsAsync). `IWorkItemRepository.ListInStateAsync`,
  `AnyOfTypeAsync`.
- Errors (codes already in both resx files, en + pt-BR): `ProcessErrors.*` (LevelNotFound, TypeNotFound, StateNotFound,
  InvalidName, InvalidColor, InvalidLevel, LevelInUse, TypeInUse, InvalidParents, InvalidHiddenField, CategoryRequired,
  InvalidTargetState, InvalidTransition), `FieldErrors.*` (NotFound, InvalidName, NameTaken, InvalidType, InvalidConfig,
  InvalidDefault), `ItemErrors.TransitionNotAllowed/InvalidReason/UnknownField/FieldRequired/InvalidFieldValue`.
- DTOs: `ProjectDetailDto(Project, Levels, Types, Fields)`; `ItemTypeDto(Id, BacklogLevelId, Name, Icon, Color,
  AllowedParentTypeIds, DescriptionTemplate, HiddenSystemFields, IsEnabled, Position, States, Transitions, Fields)`;
  `TransitionDto(FromStateId, ToStateId, Reasons)`; `ItemTypeFieldDto(FieldId, IsRequired, DefaultValue: JsonElement?,
  Position)`; `CustomFieldDto(Id, Name, Type, Config: JsonElement, Position)`; `WorkItemDto` gained `Reason` (after
  StateId) and `Custom` (JSON object keyed by field id, after Tags).
- Item create/update (REST bodies and MCP tools) accept `reason` and `custom` (object field id → value; on update only
  the keys given change, null clears). Handlers call two hooks you fill in:
  - `WorkflowRules.CheckTransition(type, fromStateId?, toState, reason) : Error?` (workflow agent).
  - `CustomValues.ApplyAsync(ctx, projectId, type, fields, typeFields, current?, input?, ct) : Result<string>` and
    `ItemChanges.AddCustom` (history snapshot under key `custom:{fieldId}`) (custom fields agent).
- Stub MCP classes `ProcessTools`, `FieldTools` already registered in PresentationDI.
- Process edits need permission `projects.projects.update` (+ read for reads) and project role Admin via
  `ProjectAccess.RequireAsync(ctx, key, userId, ProjectRole.Admin, ct)`. No new permissions.

## REST API (base `/api/v1.0/projects/{key}/process`; use `{id:guid}` route constraints so `order` routes don't clash)

Responses use the existing envelope (`[ProducesEnvelope<T>]` + `ToActionResult(errorMapper)`); deletes return `bool`.

Workflow agent — `ProcessController`:
| Method | Route | Body | Returns |
|---|---|---|---|
| POST | `levels` | `{ name }` — adds a portfolio level right above the requirement level | BacklogLevelDto |
| PUT | `levels/{levelId}` | `{ name }` | BacklogLevelDto |
| PUT | `levels/order` | `{ ids: [...] }` — portfolio levels only, top first | BacklogLevelDto[] |
| DELETE | `levels/{levelId}` | — portfolio only (InvalidLevel), 409 LevelInUse while types use it | bool |
| POST | `types` | `{ backlogLevelId, name, icon?, color, allowedParentTypeIds[], descriptionTemplate?, hiddenSystemFields[] }` — starts with default states one per category proposed/in-progress/resolved/completed (New, Active, Resolved, Closed) and no transitions | ItemTypeDto |
| PUT | `types/{typeId}` | same + `isEnabled` | ItemTypeDto |
| PUT | `types/order` | `{ ids }` | ItemTypeDto[] |
| DELETE | `types/{typeId}` | — 409 TypeInUse while items use it; also removes it from other types' allowed parents | bool |
| POST | `types/{typeId}/states` | `{ name, color, category }` | ItemTypeDto |
| PUT | `types/{typeId}/states/{stateId}` | `{ name, color, category }` — CategoryRequired if it leaves a required category empty | ItemTypeDto |
| PUT | `types/{typeId}/states/order` | `{ ids }` | ItemTypeDto |
| DELETE | `types/{typeId}/states/{stateId}?moveTo={stateId}` | moveTo required when items are in it; items move with a history entry (state change), CategoryRequired applies | ItemTypeDto |
| PUT | `types/{typeId}/transitions` | `[{ fromStateId, toStateId, reasons[] }]` replaces the whole set; `[]` = any-to-any | ItemTypeDto |

Custom fields agent — `FieldsController`:
| Method | Route | Body | Returns |
|---|---|---|---|
| POST | `fields` | `{ name, type, config }` | CustomFieldDto |
| PUT | `fields/{fieldId}` | `{ name, config }` (type never changes) | CustomFieldDto |
| PUT | `fields/order` | `{ ids }` | CustomFieldDto[] |
| DELETE | `fields/{fieldId}` | removes the field, its place on types and its key from every item's `custom` | bool |
| PUT | `types/{typeId}/fields` | `[{ fieldId, isRequired, defaultValue }]` in form order, replaces the set | ItemTypeFieldDto[] |

Reading the whole process stays `GET /api/v1.0/projects/{key}` (ProjectDetailDto).

## Field types, config and values (`custom` document)

Type values: `text`, `long-text`, `number`, `decimal`, `date`, `date-time`, `boolean`, `single-select`, `multi-select`,
`url`, `user`.

| Type | config | value in `custom` |
|---|---|---|
| text | `{ "maxLength"?: int ≤ 1000 }` (default 255) | string |
| long-text | `{}` | string (plain multi-line text, ≤ 10000) |
| number | `{ "min"?: int, "max"?: int }` | integer |
| decimal | `{ "min"?: number, "max"?: number }` | number |
| date | `{}` | `"yyyy-MM-dd"` |
| date-time | `{}` | ISO 8601 with offset |
| boolean | `{}` | true/false |
| single-select | `{ "options": [{ "id": string, "label": string, "color"?: "#RRGGBB" }] }` (≥1 option, unique ids/labels) | option id |
| multi-select | same as single-select | array of option ids (distinct) |
| url | `{}` | absolute http/https URL |
| user | `{}` | user id (guid string) of a project member |

Empty string / empty array / null all mean "no value" (key removed). Required fields must have a value on create and
update. On create, fields left out take the type field's default. Values for fields not on the item's type are refused
(UnknownField); keys already stored for fields no longer on the type (type changed) are kept untouched.

History: each custom value is snapshotted as readable text under `custom:{fieldId}` (option labels, not ids; user id
as text like the system `assignee`).

Hideable system fields (`SystemFields.Hideable`): description, acceptanceCriteria, priority, assignee, storyPoints,
originalWork, remainingWork, completedWork, startDate, dueDate, targetDate, tags. Title, state and parent never hide.

Workflow check: a type with no transitions allows any move. With transitions, a move from A to B (A≠B) needs a
transition A→B; staying in the same state is always allowed; on create any state is allowed. When the transition has
reasons, the reason must be one of them or null; when it has none, a reason must be null. On the same state the item
keeps its reason.

## Rules for every agent

- Touch only the files you own (listed in your brief). If you truly need to change another file, keep it minimal and
  say so in your report.
- Never edit existing migrations. Don't add migrations unless unavoidable (then use timestamps 20261210120100+ for the
  workflow agent, 20261210120200+ for the custom fields agent).
- Never print or commit secrets from appsettings files; don't stage appsettings.json.
- Code, comments and docs in English; user-facing pt-BR only in resx / i18n.
- Build and run your tests before finishing (integration tests use Testcontainers/Docker, filter to your classes).
- When done, commit on your worktree's branch with a conventional commit (`feat(projects): ...`), a body that ends
  with a `Tests:` line, and NO Co-Authored-By trailer. Do not push. Report the branch name, commit hash, what you
  built, any decision you took, and anything left undone.
