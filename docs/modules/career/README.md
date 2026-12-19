# Career Module

> The user's working life as facts, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: C1 to C6 built.** C1: profile, companies, positions, salaries, projects, technologies with
> their time, the daily log, credentials, Notes page links, privacy mode for salaries, MCP. C2: the inbox of
> drafts, the import of a resume or profile (file or text, app or MCP) read by AI, and the Assistant's log
> drafts. C3: achievements (STAR, XYZ or free) from log entries, with "Write with AI" and a writing guide.
> C4: rule profiles, saved resumes with three templates, rule checks and PDF by print. C5: resumes generated
> with AI from a rule profile and a target, and refined by instruction. C6: LinkedIn texts and the GitHub profile, with
> limits and copy. See the [project](../../projects/2026-12-18-career-module/README.md) and its [spec](../../projects/2026-12-18-career-module/spec.md).

Three layers: **facts** (what happened) → achievements → outputs (resumes, LinkedIn, GitHub). C1 builds
the facts. A **company** has **positions** (a title for a period; a promotion is a new position); a
position has its **salary history** and its **projects** (a project without a position is personal).
**Technologies** are one list per user, linked to positions, projects and **log entries**: the short
notes of the day's work. **Credentials** are education, certifications, courses, languages and awards.
The **profile** is the resume header.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Career.*` (Abstractions, Domain, Application, Persistence,
  Presentation, Infrastructure), schema `career`, tables `car001`–`car015`. No
  outbox and no events; Infrastructure holds `CareerImportBackgroundService`, which reads the queued
  imports.
- **Frontend:** `client-web/src/modules/career` — Overview (`/carreira`), Inbox (`/carreira/caixa`, with
  the Import button; `?import={id}` shows every draft of one import), Achievements (`/carreira/conquistas`;
  `?fromLog={id}` opens a new one from that log entry), Documents (`/carreira/documentos`; the editor at
  `/carreira/documentos/{id}`, `novo` for a new resume, `novo?tipo=linkedin|github` for the others), Rules (`/carreira/regras`), Log (`/carreira/registro`),
  Companies and positions (`/carreira/empresas`, a position opens in a drawer with its salaries and
  projects), Projects (`/carreira/projetos`), Technologies (`/carreira/tecnologias`), Education and
  certifications (`/carreira/formacao`) and Profile (`/carreira/perfil`).
- **Permissions:** `career.profile.read|update` and CRUD on `career.companies`, `career.positions`,
  `career.salaries`, `career.projects`, `career.technologies`, `career.log`, `career.achievements`,
  `career.rules`, `career.documents` and `career.credentials`, plus
  `career.imports.read|create` and `career.inbox.read|update`, under the `career` feature flag. Members get `career.*`. Salaries are a resource of their own, so a key
  can be denied them and keep the rest.
- **Notes boundary:** `INotePageLookup` in `Notes.Abstractions` (`GetTitlesAsync`: the titles of the
  pages the user can read, by id). Career uses it only to check a link; the screens pick and create pages
  with the Notes hooks. Career never reads Notes tables.
- **AI boundary:** `ITextCompletion` and `IFileReading` in `Assistant.Abstractions` (Gemini, the user's
  own key). Only the import content, or the work an achievement is written from, goes to the model; salaries never do.
- **Files boundary:** `ILibrary` keeps an uploaded resume in the library's "Career" folder
  (`LibraryModules.Career`); an import can also point at a file already in the library.
- **Bell:** `IProcessNotifier` (Channels) shows the import as a process, category `career.import`.
- **Today:** the user's day comes from `IEffectiveTimeZoneResolver` (Identity), for a log entry without a
  date and for open ends in technology time.

## Data

| Table | Holds |
|---|---|
| `car001_profile` | Per user (the key): full name, headline, e-mail, phone, location, links (jsonb, up to 10 `{label, url}`) |
| `car002_company` | Name, website, location, Notes page |
| `car003_position` | Company (no cascade), title, employment type (`clt`, `pj`, `intern`, `freelance`, `other`), work mode (`onsite`, `hybrid`, `remote`, optional), start, end (null = current), summary, Notes page |
| `car004_salary` | Position (deleted with it), effective from, amount (numeric 14,2), currency (ISO 4217), period (`monthly`, `yearly`, `hourly`), benefits, note |
| `car005_project` | Position (optional, no cascade), name, context, role, summary, impact, start, end, link, repository, Notes page |
| `car006_technology` | Name (unique per user ignoring case), category (`language`, `framework`, `database`, `cloud`, `tool`, `practice`, `other`) |
| `car007_technology_link` | A technology on exactly one owner: a position, a project, a log entry or an achievement (a CHECK); deleted with either side |
| `car008_log_entry` | Date, kind (`decision`, `delivery`, `learning`, `problem`, `note`), text (up to 4,000), position and project (both optional; set to null when they are deleted) |
| `car009_achievement` | Position and project (both optional; set to null when they are deleted), title (up to 200), format (`star`, `xyz`, `free`), situation, task, action, result (up to 2,000 each), metric (up to 200), the finished text (up to 2,000), language (`pt-BR`, `en`) |
| `car010_achievement_source` | The log entries an achievement was written from (deleted with either side) |
| `car014_rule_profile` | Name, language, max pages, min and max bullets per position, the format bullets come from (`star`, `xyz`, `any`), every bullet with a number, technologies to show (jsonb ids), instructions |
| `car015_document` | Kind (`resume`, `linkedin`, `github`), title, note, target (job or posting), template, language, rules (jsonb copy of the profile), rule profile and copied-from document (both set to null when deleted), content (jsonb, spec §5.1), origin (`manual`, `ai`) |
| `car011_credential` | Kind (`education`, `certification`, `course`, `language`, `award`), title, institution, level, start, end, link, details |
| `car012_import` | Source (`file` with a library file, or `text` up to 100,000 chars, a CHECK), origin (`app`, `mcp`), status (`queued`, `reading`, `read`, `failed`), error, started at |
| `car013_draft` | Kind (`company`, `position`, `project`, `credential`, `log-entry`), payload (jsonb, the fields of the record to create), ref (its key inside the import), import (deleted with it) or none for the Assistant, suggested match, status (`pending`, `approved`, `rejected`, `merged`), the record it became |

## Rules

- **Technology time** is the union of the periods of the positions and projects linked to the
  technology, overlaps counted once and back-to-back days joined; an open end runs to the user's today
  and the future counts nothing. A project without dates takes each missing date from its position; a
  personal project without a start has no period. Months = days / (365.25 / 12), rounded. Log entries add
  no time; they count as uses. Achievements add no time either.
- **Technologies are created on the fly.** `POST /technologies` with a name that exists (ignoring case)
  returns the existing one, so every form's picker can create freely. Renaming onto another's name is a
  conflict.
- **Deleting** a company with positions, or a position with projects, is refused (conflict): the user
  deletes or moves them first. A position takes its salaries with it. Deleting a project or a position
  keeps their log entries, without the link. Deleting a technology unlinks it everywhere.
- **A log entry** without a date is the user's today. With a project and no position, the position comes
  from the project; a position and a project of another position are refused. An entry the user types is
  final (no draft); the Assistant's notes are drafts (below).
- **Notes page links** must be a page the user can read when set or changed; a link already saved is
  never re-checked, so a page deleted later stays as a dangling link (the screen shows it as missing) and
  the record can still be saved.
- **Salaries are private:** no link to Finances, never sent to AI, and privacy mode (the eye of Finances,
  now shared in `src/components/privacy.tsx`, remembered in the browser under the same key) masks every
  amount. The position drawer shows each value's change from the previous one in percent, when currency
  and period are the same.
- **Achievements:** STAR keeps situation, task, action and result; XYZ keeps result (X), metric (Y) and
  action (Z); free keeps only the text. A title and the finished text are required. Position and project
  follow the log entry's rule (the position comes from the project). Sources must be the user's log
  entries; deleting an entry drops it from the sources, deleting an achievement keeps its entries.
- **Write with AI** sends the position and company, the project's fields, the chosen log entries and the
  user's notes (never a salary) and gets back the fields, the finished text and questions about what is
  missing ("which number shows the result?"). It saves nothing: the form shows the proposal and the user
  saves. It needs log entries, a project or notes. The writing guide beside the form is static text.
- **Rule profiles:** name (up to 100), language, max pages (1–10), min and max bullets per position
  (0–20, min not above max), the format bullets come from (`star`, `xyz`, `any`), "every bullet with a
  number", technologies to show, free instructions (up to 4,000). A document keeps a **copy** of its
  profile's rules: editing or deleting the profile never changes it; picking another profile copies that
  one; a copy of a document keeps its original's copy.
- **Checks** (`POST documents/check`, pure function in the domain): each experience item between min and
  max bullets; each bullet with a digit, `%` or a currency (`R$`, `US$`, `$`, `€`, `£`); each bullet that
  came from an achievement in the profile's format (typed bullets are skipped); each highlighted
  technology in the skills or a bullet. The page count is checked in the browser from the rendered A4
  sheet. They are warnings: nothing blocks saving or exporting.
- **Documents:** a resume needs a title (up to 200), a template (`classic`, `compact`, `two-column`), a
  language and content in the §5.1 shape (up to 200,000 chars of JSON). Texts are copies: editing a
  bullet never changes its achievement. "New resume" assembles, in the browser, the profile header, the
  positions newest first with their best achievements (the profile's format first, then with a number,
  then newest; up to the profile's max, 4 without one), the used technologies grouped by category and
  the credentials. "Export PDF" is the browser's print of the sheet alone.
- **Generate with AI** (`POST documents/generate`): the rule profile, the language, an optional target
  (job title or pasted posting, up to 8,000) and extra instructions (up to 2,000). The context is the
  profile header, positions with their projects and achievements (with ids), technologies with their
  months and credentials. **Salaries are never read** to build it (a test asserts no amount reaches the
  prompt), and Notes pages only when "include the linked Notes pages" is ticked (up to 10 pages, 4,000
  characters each, through Notes' page-text port). The answer is the §5.1 JSON; ids the user does not own
  are dropped, so a line can only claim to come from the user's records. It returns the content and the
  warnings and saves nothing: the editor shows it and the user saves (`origin` `ai`).
- **Refine** (`POST documents/refine`): the current content (saved or not), an instruction and the rules;
  the AI sees only the resume and the request and answers the whole resume, which replaces the content
  with one level of undo in the editor.
- **LinkedIn and GitHub** (C6): documents of kind `linkedin` and `github`, with the same rule profiles,
  checks, generation and refine, and no template. LinkedIn sections: `headline` and `about` (a body) and
  `experience` (items whose bullets are the description's lines, so the bullet rules apply). GitHub:
  `readme` (a Markdown body) and `repositories` (items with a title, the repository, and a `description`).
  The editor shows one text per field with its limit (headline 220, About 2,600, experience description
  2,000, repository description 350; a warning above it when over, never a block) and a copy button; the
  README is rendered beside it (sanitized). "New" assembles, in the browser, the profile headline and the
  positions with their best achievements (LinkedIn), or a short README (name, headline, the longest used
  technologies, the profile's links) and one description per project with a repository (GitHub). The
  technology check also reads bodies and descriptions.
- **Import:** creating one only queues it (file: PDF or image). Every 5 s the job takes the oldest queued
  import, marks it reading, asks the AI for JSON (companies, positions with `companyRef`, projects with
  `positionRef`, credentials; technologies as names; no salaries or achievements), and writes one draft
  per item in one transaction. An answer that is not that JSON fails the import and creates nothing. An
  import reading for over 10 minutes is marked failed. The bell follows it as a process
  (`career.import:{id}`, 2 steps: reading, drafting) and its link opens the inbox on that import; the
  end (done or failed) also goes to the user's e-mail/Telegram per their preferences.
- **Matching:** each draft suggests an existing record that looks like the same thing — a company by name
  ignoring case, accents, punctuation and suffixes (Ltda, S.A., Inc...); a position by title and an
  overlapping period at that company; a project by name; a credential by title and institution.
  Technologies match by name with aliases (`dotnet` = `.NET`, `postgres` = `PostgreSQL`...).
- **Approve** creates the record through the same rules as a form; missing technologies are created
  (category `other`). A child points at its parent draft (`companyRef`/`positionRef`) or at an existing
  record (`companyId`/`positionId`): approving it approves a pending parent first; a rejected parent
  blocks it until the user picks an existing one. **Approve all** goes companies → positions → projects →
  the rest and skips what fails. **Merge** fills only the empty fields of the existing record and adds
  the technologies; a log draft cannot be merged. **Edit** replaces the payload, checked against its kind.
  A closed draft cannot change.
- **Assistant log drafts:** the `note_career_log` tool (and `career_create_log_draft` on MCP) never writes
  the log directly: it leaves a `log-entry` draft, which the user approves in the inbox.
- Every record belongs to one user; another user's id is not found.

## API

All under `/api/v1/career`, with the envelope and errors of the rest of the API:

| Resource | Calls |
|---|---|
| `profile` | `GET`, `PUT` (replaces every field) |
| `companies` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `positions` | `GET ?companyId=`, `POST`, `PUT {id}`, `DELETE {id}` — each with `technologyIds` |
| `salaries` | `GET ?positionId=`, `POST` (with `positionId`), `PUT {id}`, `DELETE {id}` |
| `projects` | `GET ?positionId=`, `POST`, `PUT {id}`, `DELETE {id}` — each with `technologyIds` |
| `technologies` | `GET` (each with `months`, `positionIds`, `projectIds`, `logEntries`), `POST`, `PUT {id}`, `DELETE {id}` |
| `log-entries` | `GET ?from=&to=&projectId=&kind=`, `POST` (`occurredOn` optional), `PUT {id}`, `DELETE {id}` |
| `credentials` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `achievements` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` — each with `technologyIds` and `logEntryIds`; `POST write` (`{format, language, logEntryIds, projectId, positionId, notes}`) returns a proposal |
| `rule-profiles` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `documents` | `GET` (with content), `POST` (`kind`, `title`, `note`, `target`, `templateKey`, `language`, `ruleProfileId`, `content`, `copiedFromId`), `PUT {id}`, `DELETE {id}`; `POST check` (`{content, rules}`) returns the warnings; `POST generate` (`{ruleProfileId, language, target, instructions, includeNotesPages}`) and `POST refine` (`{content, instruction, language, rules}`) return `{content, warnings}` |
| `imports` | `GET` (the last 30), `POST text` (`{text}`), `POST file` (multipart), `POST library-file` (`{libraryFileId}`) |
| `drafts` | `GET ?importId=` (pending ones, or every draft of an import), `PUT {id}` (the payload), `POST {id}/approve`, `POST {id}/merge` (`{targetId}`, default the match), `POST {id}/reject`, `POST approve-import/{importId}` |

Updates replace every field. Error codes are `Career.*` (`CompanyNotFound`, `InvalidPosition`,
`CompanyHasPositions`, `TechnologyExists`, `ProjectOutsidePosition`, `NotesPageNotFound`...), localized in
`PandoraMessages`.

## MCP

`career_*` tools in two classes: `CareerEmploymentTools` (profile, companies, positions, salaries) and
`CareerWorkTools` (projects, technologies, log entries, credentials) — a list, create, update and delete
for each, plus `career_get_profile` / `career_update_profile` — and `CareerInboxTools`:
`career_import_text`, `career_import_file` (a library file), `career_list_imports`, `career_list_drafts`,
`career_update_draft`, `career_approve_draft`, `career_approve_import`, `career_merge_draft`,
`career_reject_draft` and `career_create_log_draft` — and `CareerAchievementTools`: `career_list_achievements`,
`career_create_achievement`, `career_update_achievement`, `career_delete_achievement` and
`career_write_achievement` (a proposal, saves nothing) — and `CareerDocumentTools`: list, create, update and
delete for rule profiles and documents, plus `career_check_document` (a saved document against its rules), `career_generate_document` and
`career_refine_document` (content and warnings, saved with `career_create_document`, origin `ai`). The salary tools say in their description
that the amounts are private. `pandora_guide("career")` explains the model, technology time, Notes
links and why salaries stay private.

## Tests

- Unit (`Pottmayer.Pandora.Modules.Career.Tests`): technology time (overlaps, gaps, open ends, the
  future, projects without dates) and the rules each record checks;
  matching keys and periods, reading the AI answer (fence, partial dates, unknown values) and payload
  checks; achievement rules and reading the "Write with AI" answer; rule profiles, document content and
  the rule checks; reading the AI's resume (ids the user does not own dropped) and the generation prompt.
- Integration (`Modules/Career/CareerTests.cs`): profile replace, technology time through the API, the
  delete guards and cascades, log entry position and filters, Notes link checks and dangling links, owner
  scoping. `Modules/Career/CareerInboxTests.cs` (fake AI): a text import to drafts with matches and the
  bell process, merge filling only empty fields, approve all in order with technologies, a rejected
  parent, a failed read, a file import into the library, the Assistant's log draft.
  `Modules/Career/CareerAchievementTests.cs`: sources and technologies without time, owner scoping, what
  survives a delete, "Write with AI" (fake model) with no salary in the prompt and nothing saved.
  `Modules/Career/CareerDocumentTests.cs`: the rules copy kept through profile edits, deletes and copies,
  the check endpoint, bad content, owner scoping. `Modules/Career/CareerDocumentAiTests.cs` (fake model):
  no salary in the prompt, foreign ids dropped, warnings, nothing saved, a bad answer, refine, LinkedIn texts saved without a template. `McpCoverageTests` and `ApiDocsTests` cover the module.
- Frontend: the career lib (union of months, recency, salary changes), the position drawer (change in
  percent, privacy mode), the log's quick form, the inbox (groups, merge suggestion, approve all) and the
  achievement form ("Write with AI" fills it, only Save saves), the resume assembly and page count, and
  the editor (assembled, checked against the chosen profile, saved; generated, refined, undone, saved as `ai`; LinkedIn texts with their
  limits; a GitHub profile with the README rendered).
