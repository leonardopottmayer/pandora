# Career module: spec

[Summary](README.md)

> Designed on 2026-12-18. Steps C1–C6 (§12). Decisions D1–D6 (§2) chosen by the user on 2026-12-17/18.
>
> Related: [Notes](../../modules/notes/README.md) · [Assistant](../../modules/assistant/README.md) ·
> [Library](../2026-12-15-library/README.md) · [Receipt reader](../2026-12-16-receipt-reader/README.md)

---

## 1. What the module does

The user keeps, in one place, everything about their working life: companies, positions, how long
each lasted, salaries, projects, the technologies used, decisions taken, deliveries and the value they
produced. It is fed **retroactively** (importing existing resumes, the LinkedIn profile, notes) and
**from now on** (a quick log of the day's work).

From that base the module produces the texts that go outside:

- **resumes** in a chosen template, exported to PDF, saved as documents with a date, a note and the
  job they target;
- the **LinkedIn** headline, "About" and the text of each experience;
- the **GitHub** profile README and pinned repository descriptions.

Writing follows **rules** the user defines once and reuses (language, pages, STAR/XYZ, every achievement
with a number…), and AI helps to turn raw notes into achievements and to draft whole documents.

The model has three layers:

1. **Facts**: what happened. Stable, typed in once, never written for an audience.
2. **Achievements**: one delivery written well (STAR or XYZ), built from log entries. The reusable unit
   every output draws from.
3. **Outputs**: documents assembled from achievements and facts under a rule profile. Disposable and
   saved as many times as needed.

### What it is not

- **Not a job tracker.** No applications, interviews or recruiters (later idea, §13).
- **Not a second Notes.** Long text lives in Notes pages linked from the module (D1).
- **Not a payroll record.** Salary is history to remember and compare, not reconciled with Finances
  (D3), and it never leaves the module (§9.3).
- **No scraping.** Pandora does not fetch LinkedIn or GitHub itself; an agent reads them and sends text
  through MCP (D5).

## 2. Decisions

| # | Decision | Chosen |
|---|---|---|
| D1 | Where long text lives | **Hybrid.** Short structured fields in Career (summary, role, impact, metrics) plus an optional link to a Notes page for the long text. AI uses the fields by default and reads the page when asked. |
| D2 | Daily log | **Form plus Assistant.** A quick form in Career; the Assistant and MCP create the entry as a **draft** that the user reviews in the inbox. |
| D3 | Salary | **History only, inside Career.** A list of values per position; hidden by privacy mode; never sent to AI; no link to Finances. |
| D4 | Templates and PDF | **HTML/CSS templates in the frontend**, PDF through the browser's print. A document stores its structured content and the template key, so a backend renderer can be added later without migrating anything. |
| D5 | Import | **One pipeline, many sources**: file (PDF, image) or pasted text in the app, text or a library upload link through MCP. AI extracts drafts; the user reviews them, with duplicates suggested as merges. |
| D6 | Writing rules | **Rule profiles**: a few structured rules Pandora checks plus free instructions, saved under a name and reused. A document keeps a copy of the rules it was made with. |

## 3. Naming and coordinates

- UI name **Carreira** (en "Career"); code `Career`; schema `career`; table prefix `car`.
- Route `/carreira` in the browser; API `/api/v1/career/...`; MCP tools `career_*`.
- Permissions `career.*`, granted like the other modules; the module is registered in the feature
  flag catalog like the other modules.

## 4. Vocabulary

- **Position**: a job title held at a company for a period (a promotion is a new position).
- **Project**: a piece of work inside a position, or a personal one (no position).
- **Log entry**: a short note of the day: a decision, a delivery, a learning, a problem.
- **Achievement**: a delivery written for an audience, in STAR or XYZ (or free text).
- **Draft**: something proposed by AI (import or Assistant) waiting in the **inbox** for approval.
- **Rule profile**: named writing rules, e.g. "Backend senior EN".
- **Document**: one saved output (resume, LinkedIn or GitHub), with its content, template, rules, date
  and note.

## 5. Data model

All tables have `id uuid`, `user_id`, `created_at`, `updated_at` (null), and belong to the user.
Enum values use hyphens.

| Table | Columns (besides the common ones) |
|---|---|
| `car001_profile` | PK `user_id`; `full_name`, `headline`, `email`, `phone`, `location`, `links` jsonb (`[{label,url}]`) — the resume header |
| `car002_company` | `name`, `website`, `location`, `notes_page_id` |
| `car003_position` | `company_id`, `title`, `employment_type` (`clt`, `pj`, `intern`, `freelance`, `other`), `work_mode` (`onsite`, `hybrid`, `remote`), `start_date`, `end_date` (null = current), `summary`, `notes_page_id` |
| `car004_salary` | `position_id`, `effective_from`, `amount` numeric, `currency`, `period` (`monthly`, `yearly`, `hourly`), `benefits`, `note` |
| `car005_project` | `position_id` (null = personal), `name`, `context` (the business problem), `role`, `summary`, `impact`, `start_date`, `end_date`, `url`, `repository_url`, `notes_page_id` |
| `car006_technology` | `name` (unique per user, case-insensitive), `category` (`language`, `framework`, `database`, `cloud`, `tool`, `practice`, `other`) |
| `car007_technology_link` | `technology_id` and exactly one of `position_id`, `project_id`, `log_entry_id`, `achievement_id` (CHECK) |
| `car008_log_entry` | `occurred_on`, `kind` (`decision`, `delivery`, `learning`, `problem`, `note`), `text`, `position_id`, `project_id` |
| `car009_achievement` | `position_id`, `project_id`, `title`, `format` (`star`, `xyz`, `free`), `situation`, `task`, `action`, `result`, `metric`, `text` (the finished bullet), `language` |
| `car010_achievement_source` | PK (`achievement_id`, `log_entry_id`) |
| `car011_credential` | `kind` (`education`, `certification`, `course`, `language`, `award`), `title`, `institution`, `level`, `start_date`, `end_date`, `url`, `details` |
| `car012_import` | `source` (`file`, `text`), `origin` (`app`, `mcp`), `library_file_id`, `text`, `status` (`queued`, `reading`, `read`, `failed`), `error`, `started_at` |
| `car013_draft` | `kind` (`company`, `position`, `project`, `credential`, `log-entry`; "Write with AI" proposes into the form instead of a draft, so C3 adds no kind), `payload` jsonb, `ref` (local key inside its import), `import_id` (null when it came from the Assistant), `origin` (`import`, `assistant`), `match_id` (existing record suggested as the same), `status` (`pending`, `approved`, `rejected`, `merged`), `result_id` |
| `car014_rule_profile` | `name`, `language` (`pt-BR`, `en`), `max_pages`, `achievements_per_position` (min/max), `achievement_format` (`star`, `xyz`, `any`), `require_metric` bool, `highlight_technology_ids` jsonb, `instructions` text |
| `car015_document` | `kind` (`resume`, `linkedin`, `github`), `title`, `note`, `target` (job title or posting text), `template_key`, `language`, `rules` jsonb (copy of the profile), `rule_profile_id`, `content` jsonb, `origin` (`manual`, `ai`), `copied_from_id` |

Notes:

- **Technology time** is computed, not stored: the union of the periods of every position and project
  linked to the technology (a project without dates uses its position's; an open end is today), in
  months. A log entry or achievement link does not add time.
- **Long text**: every `notes_page_id` is optional and points to a Notes page through the Notes read
  port, like Study does. Deleting the page leaves a dangling link shown as "page not found".
- **Salary** has its own table so the AI context builder never touches it (§9.3).
- **Drafts** keep the real tables clean: approving a draft creates (or updates, on merge) the real row
  and stores `result_id`.

### 5.1 Document content

`content` is the structured document the templates render. For a resume:

```json
{
  "header": { "fullName": "…", "headline": "…", "contacts": [{ "label": "…", "value": "…" }] },
  "summary": "…",
  "sections": [
    { "kind": "experience", "items": [
      { "positionId": "…", "title": "…", "company": "…", "period": "2022-03 – now",
        "bullets": [{ "achievementId": "…", "text": "…" }] } ] },
    { "kind": "skills", "groups": [{ "label": "Backend", "items": ["C#", ".NET"] }] },
    { "kind": "education", "items": [{ "credentialId": "…", "title": "…", "institution": "…", "period": "…" }] },
    { "kind": "text", "title": "…", "body": "…" }
  ]
}
```

Texts are copies: editing a document never changes the achievement it came from, and the ids only say
where a line came from. LinkedIn and GitHub documents use the same shape with their own section kinds
(`headline`, `about`, `experience`; `readme`, `repositories`).

## 6. Facts (C1)

- Screens: **Overview** (timeline of positions, current position, top technologies by time),
  **Companies & positions** (a company with its positions, salaries and projects), **Projects**,
  **Technologies** (list with computed time and where each was used), **Profile** (resume header),
  **Credentials**.
- Every form takes a technology picker that creates a technology on the fly.
- A company, position or project can **link a Notes page** (pick an existing one or create one in a
  chosen space; the module suggests a "Carreira" folder, never forces it).
- Salaries show inside the position, with the change from the previous value (%). Privacy mode (the
  Finances eye, remembered in the browser) hides every salary amount.
- **Log**: a quick form (date = today, kind, text, project, technologies) and a list filtered by
  period, project and kind. A log entry created by the user is final; no draft.

## 7. Inbox and import (C2)

### 7.1 Inbox

One screen listing pending drafts, grouped by import (with its source and date) or under "Assistant".
Per draft: approve, edit then approve, reject, or **merge** into the suggested existing record
(`match_id`) or one the user picks. "Approve all" on an import approves its drafts in dependency order
(company → position → project → credential).

Draft kinds in C2: `company`, `position`, `project`, `credential`, `log-entry`. Technologies are not
drafts of their own: a position, project or log entry draft carries `technologies` (names), resolved on
approval to the user's technology with that name (or a known alias) or created. Salaries and
achievements are not extracted (a resume rarely has a salary; achievements arrive in C3).

A draft referencing another draft (a position whose company is a draft) uses `companyRef` /
`positionRef` (the parent's `ref`). Approving a child whose parent draft is still pending approves the
parent first; a child whose parent was rejected needs an existing parent picked by editing it
(`companyId` / `positionId` in the payload). A parent that was approved or merged gives its `result_id`.

**Merge** fills only the fields that are empty on the existing record and adds the draft's
technologies; it never overwrites what the user typed.

**Matching** (suggestions only, never automatic), against the user's records:

- company: same name ignoring case, accents and suffixes (`Ltda`, `S.A.`, `Inc`);
- position: same company (an existing one, or the company draft's match) and overlapping period;
- project: same name in the same position (likewise);
- credential: same title and institution, ignoring case and accents;
- technology: same name or a known alias (`.NET`/`dotnet`, `Postgres`/`PostgreSQL`, a small list in
  code), used when approving.

### 7.2 Import

`CreateImportCommand`: input either a library file id (PDF or image) or text (up to 100,000
characters). It stores `car012_import` as `queued` and returns at once. A job (`CareerImportBackgroundService`,
every 5 seconds) takes the oldest queued import:

1. Mark it `reading` and start the process in the bell (`IProcessNotifier`, category `career.import`,
   key `career.import:{id}`, 2 steps, link to the inbox filtered by the import).
2. Read with AI: files through `IFileReading`, text through `ITextCompletion` (both from the Assistant,
   as the receipt reader does). The instruction asks for JSON only: arrays of companies, positions
   (with `companyRef`), projects (with `positionRef`) and credentials, each with a `ref`; unknown fields
   are `null`.
3. Validate and turn each item into a `car013_draft` with `match_id` filled when §7.1 finds a match.
   Invalid items are dropped. A parse or AI failure marks the import `failed` with the error and
   creates nothing.
4. Mark it `read` and finish the process: "N drafts to review", also on email/Telegram per the user's
   preferences for `career.import`.

An import left `reading` for more than 10 minutes (a restart in the middle) is marked `failed` and its
process finished as failed.

Import is always started by the user, so there is no setting to turn it on; the import screen says the
content is sent to the user's AI provider (Gemini). Re-running an import creates a new one; the old
drafts stay as they were.

Entry points:

- **App**: an import screen with a file drop (PDF, image) and a text box. Files go to the library
  first, in its "Career" folder.
- **MCP**: `career_import_text` (text) and, for files, the existing `files_create_upload_link` followed
  by `career_import_file` with the library file id. An agent reading Notion or the LinkedIn page sends
  what it read as text.

### 7.3 Assistant and MCP log entries

The Assistant gains a tool to note the day's work ("hoje no projeto X decidi…"): it creates a
`log-entry` draft with the text, the kind, and the project and technologies it could resolve. MCP has
the same tool (`career_create_log_draft`). Drafts land in the inbox under "Assistant".

## 8. Achievements (C3)

- Screen **Achievements**: list by position and project; filter by technology, format, "without
  metric".
- Form: format STAR (situation, task, action, result), XYZ (accomplished X, measured by Y, by doing Z)
  or free; `metric`; the finished `text`; technologies; source log entries.
- **"Write with AI"**: from the selected log entries (and the project's fields), the AI proposes the
  structured fields and the finished text in the chosen format and language, and lists what is missing
  ("which number shows the result?"). The user edits and saves; nothing is saved without the user.
- From a log entry: "Turn into achievement" opens the form with that entry as a source.
- A writing guide (STAR, XYZ, action verbs, numbers) is shown next to the form, as static text.

## 9. Outputs (C4–C6)

### 9.1 Rule profiles (C4)

Screen **Rules**: create, edit, duplicate. Structured rules (§5 `car014`) plus free instructions.
Checks Pandora runs on a document's content (backend, pure function, also used by MCP):

| Rule | Check |
|---|---|
| `achievements_per_position` | each experience item has between min and max bullets |
| `require_metric` | each bullet contains a number (digit, `%`, or a currency) |
| `achievement_format` | each bullet comes from an achievement of that format (manual bullets are skipped) |
| `highlight_technology_ids` | each highlighted technology appears in the skills or in a bullet |

`max_pages` is checked by the frontend after rendering the template at print size. `language` is a
generation instruction, not checked. Results are **warnings**; nothing blocks saving or exporting.

### 9.2 Resumes (C4)

- Screen **Documents**: saved documents by kind, with title, date, target, template and note;
  open, duplicate, delete.
- **New resume (manual)**: pick a rule profile and a template; the module assembles the content from
  the profile, positions (newest first), the chosen achievements per position, skills grouped by
  technology category, and credentials. The user picks or reorders bullets, edits any text and saves.
- **Editor**: the document on the left as a list of sections, the rendered template on the right;
  check warnings on top.
- **Templates**: React components with print CSS, keyed (`classic`, `compact`, `two-column` to start),
  modeled on the user's current resumes. Plain text, one column by default, so ATS can read them.
- **PDF**: "Export PDF" opens the browser's print with the template only.
- The document copies the rule profile into `rules`, so editing the profile later does not change what
  a saved document says it followed.

### 9.3 AI generation (C5)

- "Generate with AI" in a new resume: rule profile + template + optional **target** (job title or the
  pasted job posting) + extra instructions for this run.
- Context sent to the model: profile header, positions and projects (structured fields), achievements,
  technologies with computed time, credentials. **Never salaries** (`car004` is not read by the context
  builder, and a test asserts no salary value appears in the prompt), never Notes pages unless the user
  ticks "include linked pages".
- The model answers with the §5.1 JSON; bullets point at achievement ids when they come from one. The
  result opens in the editor as an unsaved document; checks run; the user edits and saves.
- **"Refine"**: an instruction on the open document ("mais curto", "focar em liderança") sends the
  current content and the instruction back and replaces the content; one level of undo.
- MCP: `career_generate_document` returns the content and warnings; `career_create_document` (origin `ai`) saves it;
  `career_refine_document` refines content.

### 9.4 LinkedIn and GitHub (C6)

- Same documents with `kind` `linkedin` or `github`, same rule profiles and the same generation.
- No template: a text view per field, each with a **copy** button and the platform limit shown
  (LinkedIn: headline 220, About 2,600, experience description 2,000 characters), warning above it.
- GitHub: profile README in Markdown (rendered preview) and a short description per pinned repository (GitHub's 350).
- C6: a LinkedIn experience's description is its bullets, one per line, so the bullet rules apply; a repository is an
  item with a `description`.

## 10. API and MCP

REST under `/api/v1/career`: CRUD for profile, companies, positions, salaries, projects, technologies,
log entries, achievements, credentials, rule profiles and documents; `imports` (create, get, list);
`drafts` (list, approve, approve-all by import, reject, merge, update); `achievements/write`,
`documents/generate`, `documents/refine` (C5: on any content, saved or not), `documents/check` (C4 checks any content against given rules,
saved or not; the MCP tool checks a saved document).

MCP: one tool per command and list query, as the other modules, plus `pandora_guide("career")`
explaining the layers, the inbox and that salaries are private. Salary tools exist but are marked
sensitive in their description.

## 11. Screens (menu)

Carreira → Overview · Log · Inbox (badge with pending drafts) · Achievements · Documents · Rules ·
Records (Companies & positions, Projects, Technologies, Credentials, Profile) · Import.

## 12. Steps

| Step | What | Done when |
|---|---|---|
| C1 | Facts: schema, profile, companies, positions, salaries, projects, technologies + links, log, credentials, Notes links, privacy for salaries, screens, MCP | the user types their career history and log entries and sees the timeline and technology time |
| C2 | Inbox and import: drafts, matching, approve/merge, import from file and text (app and MCP), Assistant/MCP log drafts | a resume PDF and a pasted LinkedIn text become drafts that, approved, fill the base without duplicates |
| C3 | Achievements: STAR/XYZ form, sources from log entries, "Write with AI", writing guide | log entries turn into achievements with AI help |
| C4 | Rule profiles, documents, resume editor, three templates, checks, PDF by print | a resume is assembled by hand, checked, saved with a note and exported to PDF |
| C5 | AI generation and refine for resumes, target posting, MCP generate/save | a new resume is generated from a rule profile and a posting, refined and saved |
| C6 | LinkedIn and GitHub documents, copy view with limits | the LinkedIn and GitHub texts are generated, checked against limits and copied |

Each step ships with its tests, docs in `docs/modules/career` (en + pt-BR) and MCP coverage.

## 13. Later ideas (not in C1–C6)

- PDF rendered in the backend (Gotenberg) so MCP returns the file (D4 keeps this open).
- Reading public GitHub repositories to suggest projects and technologies.
- Job applications tracker (company, posting, document sent, stages).
- Linking Projects-module items or commits to log entries.
- Salary comparison chart across positions.

## 14. Testing

- Unit: technology time (overlaps, open ends, projects without dates), matching rules, rule checks,
  import JSON validation, draft dependency order, document content validation.
- Integration with fake `IFileReading` / `ITextCompletion`:
  - import of text and file creates drafts; parse failure marks `failed` and creates nothing;
  - approve-all creates rows in order; merge updates the matched row; rejected parent blocks the child;
  - Assistant log draft lands in the inbox;
  - generation prompt never contains a salary amount;
  - permissions per endpoint, MCP coverage, `ApiDocsTests`.
- Frontend: forms, inbox actions, editor checks, page-count warning, privacy mode on salaries.
- Migrations: apply → rollback → apply locally.
