# Study Module

> Spaced-repetition study over the user's Notes, inside the Pandora modular monolith.
> **Language:** English is the primary documentation. 🇧🇷 [Versão em português](pt-BR/README.md).
>
> **Status: E5 built** (topics, Notes sources, manual cards, FSRS, Today and the review session, MCP;
> AI card generation from pages, drafts, changed pages; AI grading and the source excerpt on a miss;
> the daily reminder and the settings screen; the topic tree with mastery, AI-suggested next topics and
> a starter page in Notes). The steps of the project are done — see the
> [project](../../projects/2026-12-13-study-module/README.md) and its [spec](../../projects/2026-12-13-study-module/spec.md).

A **topic** is something the user studies ("Kafka"). Its **sources** are Notes folders or pages; Notes
owns the content and Study only references it. A topic holds **cards**, and each card comes back when
the topic's **review method** says it is due. **Today** gathers the cards due across topics, and the
**review session** shows them one at a time.

## Quick facts

- **Backend:** `Pottmayer.Pandora.Modules.Study.*`, schema `study`, tables `stu001`–`stu007` and the
  transactional outbox (`study.tars_outbox_message`). `Infrastructure` holds the reminder sweep.
- **Frontend:** `client-web/src/modules/study` — Today (`/study`), the review session
  (`/study/review?topicId=`), topics (`/study/topics`) and a topic with its cards and sources
  (`/study/topics/:id`), the topic's drafts (`/study/topics/:id/drafts`) and the settings
  (`/study/settings`). Ctrl K has "Start review".
- **Permissions:** `study.topics.*`, `study.cards.*`, `study.reviews.read|create`, under the `study`
  feature flag. Members get `study.*`.
- **Notes boundary:** `INoteStudySource` in `Notes.Abstractions`: `ReadAsync` (a folder or page, with or
  without children, as page titles and versions) and `ReadPageTextAsync` (a page's readable text, block by
  block with the block ids). Study never reads Notes tables.
- **AI:** generation goes through `ITextCompletion` (`Assistant.Abstractions`), so it needs an enabled
  Assistant profile and `assistant.commands.run`, like Notes' AI actions.

## Extension points

Each is chosen by a string key and registered in `ApplicationDI`; `StudyCatalog` looks them up and
`GET /study/catalog` lists them.

| Point | Interface | Built |
|---|---|---|
| Review method | `IReviewScheduler` (`Initial`, `Next`, default parameters as JSON) | `fsrs` (FSRS-6, default weights, retention 0.9, max interval 36 500 days) |
| Card kind | `ICardKind` (validates the content JSON, cuts what the review shows before the answer) | `basic`, `multiple-choice`, `short-answer`, `explain` |
| Grader | `IAnswerGrader` (suggests a rating and feedback) | `self` (no suggestion), `exact` (choices; short answer ignoring case, accents and spaces), `ai` (short answer and explain, through the Assistant) |

A card's grader is its own key, else its kind's default, else `self`. Defaults: basic `self`,
multiple-choice `exact`, short answer and explain `ai`.

## Data

| Table | Holds |
|---|---|
| `stu001_topic` | Name, description, parent topic (`parent_id`, null at the top; deleting a parent lifts its children), method key and parameters (jsonb), new cards and reviews per day, archived |
| `stu002_topic_source` | A Notes folder or page per row, with or without children; unique per topic |
| `stu003_card` | Kind, grader key, content (jsonb), origin (`manual`, `ai`), status (`draft`, `active`, `suspended`, `archived`), source page, its version and the block ids a generated card is based on (jsonb) |
| `stu004_card_schedule` | Per card **and method**: due date, method state (jsonb), reps, lapses, last review |
| `stu005_review` | The append-only log: rating, answer, suggested rating, duration, due before/after, undone at |
| `stu006_source_page` | Per topic and Notes page: the version last generated from or marked as seen, last generation time |
| `stu007_settings` | Per user: reminder on/off and local time, the limits a new topic starts with, the last reminder slot handled. No row means the defaults (off, 08:00, 10 new, 100 reviews) |

## Rules

- **Today** counts days in the user's time zone. Cards in learning (answered today, due before the day
  ends) have no limit; due cards are ordered by how overdue they are relative to their interval and
  capped at the topic's reviews per day; new cards are capped at new cards per day, minus what was
  already reviewed or introduced today. Topics take turns in the list.
- **Answering** stores the rating the user picked; a grader's suggestion is kept beside it, never applied
  on its own, and so is its feedback. `check` grades and reveals the card without storing anything.
- **The `ai` grader** sends the question, the reference (answer and other accepted spellings, or the key
  points) and the typed answer to the Assistant (`ITextCompletion`) and reads back
  `{"rating", "feedback"}`. An empty answer is `again` and a short answer that matches exactly is
  `good`, both without a call. A provider failure or an unreadable reply never blocks the review:
  `check` returns no suggestion with `graderFailed: true` and the user rates alone.
- **On `again`**, the review screen keeps the card and shows its source excerpt (the text of the blocks
  it comes from, with a link to the Notes page) until the user goes on. A card written by hand names no
  blocks, so it shows only the link; a card without a page goes straight on.
- **Undo** marks the card's last live review as undone and rebuilds the schedule by replaying the rest.
- **Switching a topic's method** replays every card's live log with the new method, from the card's
  creation, so switching back gives the same dates.
- **The daily reminder** is a sweep that runs once a minute. When the reminder time has passed in the
  user's zone (by at most 30 minutes; a later start skips the day), it counts today's session (the Today
  number, limits applied) and sends `NotifyUserRequested` (category `study.reminder`, template
  `study.reminder.due`: "12 cards para revisar hoje" plus one line per topic) through the outbox. A day
  with nothing to review sends nothing. Either way the slot is recorded, so the day is handled once;
  changing the time clears it. Channels and quiet hours are the user's Notifications settings.
- **Default limits** in the settings fill the limits of a topic created without its own; existing topics
  keep theirs.
- **Topics form a tree.** A topic can sit under any of the user's topics except itself or one below it.
  The Topics screen shows the tree with each topic's **mastery**: the share of its cards whose interval
  reached 21 days (Anki's "mature", for any method); a topic without cards shows as "to study", a gap.
- **Next topics.** The AI looks at the tree (names, parents, cards, mastered) and proposes 3 to 5 topics:
  subtopics of one topic, or from the whole tree. Nothing is created until the user picks one. The pick
  becomes a topic under that parent and, if the user keeps the box ticked, a **starter page**: a draft
  the AI writes (headings and lists only), created in Notes in the folder chosen (by default the
  parent's first folder source, else the default space) and added as the topic's page source. A failed
  page leaves the topic.
- Review times are stored to the microsecond (PostgreSQL's precision) so replays are exact.
- A source whose folder or page is gone, archived or not the user's shows as **unavailable**; its cards
  stay.

### Card generation

- One request per page. The page must be covered by one of the topic's sources. Its blocks go to the
  Assistant with the kinds wanted, about how many cards, and the topic's existing questions; a page over
  32,000 characters is read in parts cut at headings (a longer section is cut between blocks), with the
  count shared by length.
- The reply must be JSON (`{"cards": [...]}`, a bare list, or either inside a code fence). Null fields are
  dropped; each card is validated by its kind and dropped if invalid, of a kind not asked for, or
  repeating a question of the topic (drafts included; compared ignoring case, spacing and punctuation).
  Block ids not in the page are dropped.
- Valid cards are saved as **drafts** (`origin: ai`, no schedule). A draft is never reviewed and cannot
  be given a status; it is accepted (becomes active, due now as new) or discarded (deleted), in bulk and
  all-or-none. A draft can be edited like any card.
- A provider failure or an unreadable reply creates nothing for that page. The screen runs page by
  page, stops at the first failure and names the page; drafts from earlier pages stay.
- A source page is **changed** when its current version is newer than the one in `stu006`. Generating
  from it, or "mark as seen", records the current version. A page never generated from is not changed.

## API

All under `/api/v1/study`:

| Verb | Route | Does |
|---|---|---|
| GET | `catalog` | Methods, kinds (with their default grader) and graders |
| GET, PUT | `settings` | The reminder (`reminderEnabled`, `reminderTime` "HH:mm") and the default limits; the defaults when never saved |
| GET | `today?topicId=` | Cards to review now (prompts only), per-topic counts, more due/new, reviewed today, streak |
| GET, POST | `topics` | List topics (with cards / due / new / mastered counts and `parentId`); create one (optional `parentId`) |
| POST | `topics/suggestions` | `{ parentId? }`: 3 to 5 suggested topics (`name`, `description`, `reason`); creates nothing |
| POST | `topics/{id}/starter-page` | `{ folderId? }`: the AI writes a first page, created in Notes and added as a source |
| PUT, DELETE | `topics/{id}` | Edit, the parent included (a new method key replays the log); delete with everything in it |
| POST | `topics/{id}/archive`, `topics/{id}/unarchive` | Archive or bring back |
| GET, POST | `topics/{id}/sources` | List sources with their pages; add a folder or page |
| DELETE | `topics/{id}/sources/{sourceId}` | Remove a source (cards stay) |
| GET, POST | `topics/{id}/cards` | List cards with their schedule; create one |
| PUT, DELETE | `cards/{id}` | Edit content, grader or source page; delete with its history |
| POST | `cards/{id}/status` | `active`, `suspended` or `archived` |
| POST | `cards/{id}/check` | Grade an answer and reveal the card (`graderFailed`, `sourcePageId`); stores nothing |
| GET | `cards/{id}/source` | The card's page and the text of its blocks (404 when it has no readable page) |
| POST | `cards/{id}/reviews` | Store the rating and move the due date |
| POST | `reviews/{id}/undo` | Undo the card's last review |
| POST | `topics/{id}/generate` | Draft cards from one source page with the Assistant (`pageId`, `kinds`, `perPage` 1–20) |
| POST | `topics/{id}/drafts/accept`, `topics/{id}/drafts/discard` | Accept or discard drafts (`cardIds`) |
| POST | `topics/{id}/pages/seen` | Source pages stop showing as changed (`pageIds`) |

Sources list each page with `version`, `versionSeen` and `changed`.

MCP tools mirror the API (`study_*`, 27 tools); the guide topic is `study`.
