# Career Module

> The user's working life as facts, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: C1 built** (profile, companies, positions, salaries, projects, technologies with their time,
> the daily log, credentials, Notes page links, privacy mode for salaries, MCP). C2–C6 (inbox and import,
> achievements, resumes, AI generation, LinkedIn and GitHub) are planned — see the
> [project](../../projects/2026-12-18-career-module/README.md) and its [spec](../../projects/2026-12-18-career-module/spec.md).

Three layers: **facts** (what happened) → achievements → outputs (resumes, LinkedIn, GitHub). C1 builds
the facts. A **company** has **positions** (a title for a period; a promotion is a new position); a
position has its **salary history** and its **projects** (a project without a position is personal).
**Technologies** are one list per user, linked to positions, projects and **log entries**: the short
notes of the day's work. **Credentials** are education, certifications, courses, languages and awards.
The **profile** is the resume header.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Career.*` (Abstractions, Domain, Application, Persistence,
  Presentation), schema `career`, tables `car001`–`car008` and `car011`. No outbox and no
  Infrastructure project yet: C1 has no job and publishes no event.
- **Frontend:** `client-web/src/modules/career` — Overview (`/carreira`), Log (`/carreira/registro`),
  Companies and positions (`/carreira/empresas`, a position opens in a drawer with its salaries and
  projects), Projects (`/carreira/projetos`), Technologies (`/carreira/tecnologias`), Education and
  certifications (`/carreira/formacao`) and Profile (`/carreira/perfil`).
- **Permissions:** `career.profile.read|update` and CRUD on `career.companies`, `career.positions`,
  `career.salaries`, `career.projects`, `career.technologies`, `career.log` and `career.credentials`,
  under the `career` feature flag. Members get `career.*`. Salaries are a resource of their own, so a key
  can be denied them and keep the rest.
- **Notes boundary:** `INotePageLookup` in `Notes.Abstractions` (`GetTitlesAsync`: the titles of the
  pages the user can read, by id). Career uses it only to check a link; the screens pick and create pages
  with the Notes hooks. Career never reads Notes tables.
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
| `car007_technology_link` | A technology on exactly one owner: a position, a project or a log entry (a CHECK); deleted with either side. C3 widens the CHECK for achievements |
| `car008_log_entry` | Date, kind (`decision`, `delivery`, `learning`, `problem`, `note`), text (up to 4,000), position and project (both optional; set to null when they are deleted) |
| `car011_credential` | Kind (`education`, `certification`, `course`, `language`, `award`), title, institution, level, start, end, link, details |

Numbers `car009`/`car010` and `car012`+ are kept for the later steps (achievements, inbox, documents,
rule profiles).

## Rules

- **Technology time** is the union of the periods of the positions and projects linked to the
  technology, overlaps counted once and back-to-back days joined; an open end runs to the user's today
  and the future counts nothing. A project without dates takes each missing date from its position; a
  personal project without a start has no period. Months = days / (365.25 / 12), rounded. Log entries add
  no time; they count as uses.
- **Technologies are created on the fly.** `POST /technologies` with a name that exists (ignoring case)
  returns the existing one, so every form's picker can create freely. Renaming onto another's name is a
  conflict.
- **Deleting** a company with positions, or a position with projects, is refused (conflict): the user
  deletes or moves them first. A position takes its salaries with it. Deleting a project or a position
  keeps their log entries, without the link. Deleting a technology unlinks it everywhere.
- **A log entry** without a date is the user's today. With a project and no position, the position comes
  from the project; a position and a project of another position are refused. An entry the user types is
  final (no draft); drafts come in C2.
- **Notes page links** must be a page the user can read when set or changed; a link already saved is
  never re-checked, so a page deleted later stays as a dangling link (the screen shows it as missing) and
  the record can still be saved.
- **Salaries are private:** no link to Finances, never sent to AI, and privacy mode (the eye of Finances,
  now shared in `src/components/privacy.tsx`, remembered in the browser under the same key) masks every
  amount. The position drawer shows each value's change from the previous one in percent, when currency
  and period are the same.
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

Updates replace every field. Error codes are `Career.*` (`CompanyNotFound`, `InvalidPosition`,
`CompanyHasPositions`, `TechnologyExists`, `ProjectOutsidePosition`, `NotesPageNotFound`...), localized in
`PandoraMessages`.

## MCP

`career_*` tools in two classes: `CareerEmploymentTools` (profile, companies, positions, salaries) and
`CareerWorkTools` (projects, technologies, log entries, credentials) — a list, create, update and delete
for each, plus `career_get_profile` / `career_update_profile`. The salary tools say in their description
that the amounts are private. `pandora_guide("career")` explains the model, technology time, Notes
links and why salaries stay private.

## Tests

- Unit (`Pottmayer.Pandora.Modules.Career.Tests`): technology time (overlaps, gaps, open ends, the
  future, projects without dates) and the rules each record checks.
- Integration (`Modules/Career/CareerTests.cs`): profile replace, technology time through the API, the
  delete guards and cascades, log entry position and filters, Notes link checks and dangling links, owner
  scoping. `McpCoverageTests` and `ApiDocsTests` cover the module.
- Frontend: the career lib (union of months, recency, salary changes), the position drawer (change in
  percent, privacy mode) and the log's quick form.
