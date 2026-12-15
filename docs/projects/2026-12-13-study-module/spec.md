# Study module: spec

[Summary](README.md)

> Designed on 2026-12-13. Steps E1–E5 (§12).
>
> Related: [Notes](../../modules/notes/README.md) (where the study material lives) ·
> [Assistant](../../modules/assistant/README.md) (`ITextCompletion`) · [Channels](../../modules/channels/README.md)
> (reminders) · [Admin](../../modules/admin/README.md) (flags and permissions)

---

## 1. What the module does

**Study** helps the user learn and keep what they learned. The user writes what they study as pages in
Notes, groups those pages into **topics**, and the module turns them into **cards**: questions the user
answers over time. When a card comes back is decided by a **review method**, spaced repetition with FSRS
to start with: a card the user knows well comes back later and later, a card they miss comes back
tomorrow. Every day the module offers the cards that are due, mixed across topics.

```
Topic "Networks: from the URL to the response"
 ├── Sources        Notes folder "Studies/Networks" (and every page added to it later), or single pages
 ├── Cards          question and answer · multiple choice · short answer · explain in your own words
 │                  each one points to the page (and blocks) it came from
 ├── Review method  FSRS (swappable per topic)
 └── Review log     every answer ever given, never edited
```

### What it is not

- **Not a second editor.** The material is Notes pages. Study never stores the text of a page, only
  references to it.
- **Not tied to one method.** FSRS is the first review method, not the module's design. Methods, card
  kinds and graders are extension points (§4).
- **Not automatic.** AI proposes cards and grades answers; the user approves cards before they enter
  the queue and can always override a grade.

---

## 2. Naming and coordinates

| Thing | Value |
|---|---|
| Module name | `Study` (UI: "Estudos" in pt-BR, "Study" in en) |
| Backend projects | `Pottmayer.Pandora.Modules.Study.{Abstractions,Contracts,Domain,Application,Infrastructure,Persistence,Presentation}` |
| PostgreSQL schema | `study` |
| Table prefix | `stuXXX_`, PK `uuid_generate_v7()` |
| Options section | `Pandora:Study` |
| API base | `/api/v{version}/study`, JWT |
| Frontend | `client-web/src/modules/study` (routes in §10) |
| Migrations | `migrations/migrations/study/` |
| Permissions | `study.topics.*`, `study.cards.*`, `study.reviews.*` (§11) |
| Module flag | `study`, in Admin |

---

## 3. Principles

1. **Notes owns the content.** Pages are created, edited, moved and deleted in Notes. Study keeps page
   and folder ids, the page version a card was made from, and block ids for the excerpt.
2. **Only what the user links is used.** A topic's sources decide which pages Study and the AI read;
   the rest of Notes is never touched.
3. **The review log is the truth.** Every answer is an append-only row. A card's schedule is derived
   state that any method can rebuild by replaying the log (§4.1), so switching methods loses nothing.
4. **Three extension points, chosen by key.** Review method, card kind and grader are interfaces with
   implementations registered under a key (§4). Adding one does not touch the others.
5. **The AI proposes, the user decides.** Generated cards arrive as drafts. AI grades are suggestions
   the user can change before they count.
6. **Nothing disappears silently.** A source page that changes flags its cards for review; a page that
   is deleted leaves its cards working, marked "source missing".

---

## 4. Extension points

All three live in `Study.Abstractions`, are registered in DI by key, and are listed by
`GET /study/catalog` so the screens build their pickers from it.

### 4.1 Review method — `IReviewScheduler`

```csharp
public interface IReviewScheduler
{
    string Key { get; }                                   // "fsrs"
    JsonObject DefaultParameters { get; }                 // stored per topic, editable later
    ScheduleState Initial(DateTimeOffset now, JsonObject parameters);
    ScheduleState Next(ScheduleState current, Rating rating, DateTimeOffset reviewedAt, JsonObject parameters);
}

public sealed record ScheduleState(DateTimeOffset DueAt, JsonObject Data);   // Data is the method's own
public enum Rating { Again, Hard, Good, Easy }                                // stored as again|hard|good|easy
```

- Every method speaks the same four ratings. A method that only needs right/wrong maps `again` to
  wrong and the rest to right.
- `Data` is opaque to the rest of the module (FSRS keeps stability, difficulty, state; a fixed-interval
  method would keep a step index).
- **Switching a topic's method** replays each card's log through the new method, in order, and stores
  the result. The same replay rebuilds the schedule after an undo (§8.4).
- **First method: FSRS**, the latest published version (FSRS-6, the one Anki ships), implemented from
  the open-spaced-repetition reference formulas with its default parameters and a desired retention of
  0.9. Fitting the parameters to the user's own log is a later idea (§13).
- Later methods (not built now): fixed intervals (1, 3, 7, 14, 30, 60 days), Leitner boxes, free review.

### 4.2 Card kind — `ICardKind`

```csharp
public interface ICardKind
{
    string Key { get; }                                   // "basic", "multiple-choice", ...
    string DefaultGrader { get; }
    Result Validate(JsonObject content);                  // shape of the card's content
    JsonObject ForReview(JsonObject content);             // what the screen shows before the answer (no answer leaked)
}
```

| Kind | Content | Default grader |
|---|---|---|
| `basic` | `{ front, back }` | `self` |
| `multiple-choice` | `{ question, options[], correct[], explanation? }` | `exact` |
| `short-answer` | `{ question, answer, accept[]? }` | `ai` (`exact` against `accept` first) |
| `explain` | `{ prompt, keyPoints[] }` | `ai` |

Text fields are plain text with light markdown (code spans and blocks, lists), rendered read-only.

### 4.3 Grader — `IAnswerGrader`

```csharp
public interface IAnswerGrader
{
    string Key { get; }                                   // "self", "exact", "ai"
    Task<Result<GradeSuggestion>> GradeAsync(GradeRequest request, CancellationToken ct);
}

public sealed record GradeSuggestion(Rating Rating, string? Feedback);
```

- `self`: no suggestion; the user picks the rating after seeing the answer.
- `exact`: compares the choice or the normalized text (case, accents and spaces ignored).
- `ai`: sends the card, the reference answer and the user's answer to `ITextCompletion` and asks for a
  rating and short feedback (what was right, what was missing) as JSON. A provider failure falls back
  to `self`, it never blocks the review.
- The rating that counts is always the one the user confirms (§8.3).

---

## 5. Sources and Notes

### 5.1 Sources

A topic has any number of sources:

- **Folder:** a Notes folder, with or without its subfolders. Pages added to it later are included
  automatically.
- **Page:** a single page (its sub-pages only if the user ticks "include sub-pages").

Tags as a source kind are a later idea (§13).

### 5.2 What Notes adds

A read port in `Notes.Abstractions`, implemented in Notes, so Study never reads Notes tables:

```csharp
public interface INoteStudySource
{
    // A folder (its pages and their sub-pages; subfolders too when IncludeChildren) or a page (and its
    // sub-pages when IncludeChildren). Fails with Notes' not-found error when gone or not the user's.
    Task<Result<NoteStudySource>> ReadAsync(Guid userId, NoteStudySourceRef source, CancellationToken ct);
}

public enum NoteStudySourceKind { Folder, Page }
public sealed record NoteStudySourceRef(NoteStudySourceKind Kind, Guid Id, bool IncludeChildren);
public sealed record NoteStudySource(string Name, IReadOnlyList<NoteStudyPage> Pages);
public sealed record NoteStudyPage(Guid PageId, string Title, long Version, DateTimeOffset? UpdatedAt);
```

> **As built in E1:** one read call instead of `ListPagesAsync`; archived pages are left out.
> **As built in E2:** `ReadPageTextAsync(userId, pageId)` returns `NoteStudyPageText(PageId, Title,
> Version, Blocks)`, each block `NoteStudyBlock(Id, Text)` with the readable text Notes already derives
> (a heading starts with `#`).

- Reads respect the user's Notes permissions; without them the source shows as "unavailable", not an
  error (as Goals does with Finances).
- Creating a page or folder from Study calls Notes' existing create endpoints from the screen, with the
  space and folder the user picks. The first time, the picker suggests a space "Estudos", created only
  if the user accepts; it is an ordinary space.

### 5.3 Changes to a source page

Study records, per topic and page, the page version its cards were last generated or reviewed against.
When the current version is newer, the topic shows "N pages changed" with two actions: generate cards
for what is new, or open the cards of that page to edit them. Nothing changes on its own.

A page that is deleted or no longer reachable keeps its cards active; they show "source missing" and
lose the excerpt link.

---

## 6. Data model

All tables in schema `study`, with `user_id` on every row the user owns.

| Table | Columns (besides `id`, `created_at`, `updated_at`) |
|---|---|
| `stu001_topic` | `user_id`, `name`, `description`, `icon`, `color`, `parent_id` (null; the tree is E5), `scheduler_key`, `scheduler_params` jsonb, `new_cards_per_day` (10), `reviews_per_day` (100), `archived_at` |
| `stu002_topic_source` | `topic_id`, `kind` (`folder`, `page`), `notes_folder_id`, `notes_page_id`, `include_children` |
| `stu003_card` | `topic_id`, `kind`, `grader_key` (null = the kind's default), `content` jsonb, `origin` (`manual`, `ai`), `status` (`draft`, `active`, `suspended`, `archived`), `source_page_id`, `source_block_ids` jsonb, `source_page_version`, `source_missing` |
| `stu004_card_schedule` | PK (`card_id`, `scheduler_key`), `due_at`, `data` jsonb, `reps`, `lapses`, `last_reviewed_at` |
| `stu005_review` | `card_id`, `reviewed_at`, `rating`, `grader_key`, `answer`, `suggested_rating`, `feedback`, `duration_ms`, `scheduler_key`, `due_before`, `due_after`, `undone_at` |
| `stu006_source_page` | PK (`topic_id`, `page_id`), `version_seen`, `last_generated_at` |
| `stu007_settings` | PK `user_id`, `reminder_enabled`, `reminder_time` (local time; zone from Identity), `default_new_cards_per_day`, `default_reviews_per_day` |

- Enum values use hyphens (`multiple-choice`, `short-answer`), as everywhere in Pandora.
- `stu005_review` is never updated except `undone_at`; replays skip undone rows.
- `stu004` keeps one row per method a card was ever scheduled with, so switching back is instant.
- Each step creates only the tables it uses, as new migrations.

---

## 7. Card generation (E2)

1. On a topic, "Generate cards" picks pages from the sources (all changed pages by default), the kinds
   wanted and an approximate number per page (default 5).
2. For each page, `ReadPageTextAsync` gives the blocks; pages over 32,000 characters are split at
   headings (a longer section between blocks), and the count is shared by length. Notes' summary refuses
   such pages instead, so this split lives in Study.
3. `ITextCompletion` gets an instruction to return a JSON list of cards of the requested kinds, each
   with the block ids it is based on, mixing simple and deeper questions.
4. Each card is validated by its kind; invalid ones are dropped and counted. Cards whose question
   repeats an existing card of the topic are dropped.
5. The result is a list of **drafts** on a review screen: accept, edit, discard, one by one or in bulk.
   Only accepted cards become `active` and get a schedule.

Generation runs in the request (one page at a time, progress shown); provider failures name the page
and keep the drafts already created.

---

## 8. Reviewing

### 8.1 Today

`GET /study/today?topicId=` returns the cards due now, at most the topic's (or the settings') daily
limits for new and review cards:

- Overdue cards first, the most overdue (relative to their interval) first; then due cards; then new
  cards up to the new-card limit.
- Topics interleaved, so the same topic does not come in a long run.
- A count of what is left beyond the limits, so the screen can offer "keep going".

### 8.2 Answering

The screen shows the card from `ForReview`. By kind:

- `basic`: the user thinks, taps "show answer", sees the back.
- `multiple-choice`: the user picks; the screen shows right and wrong and the explanation.
- `short-answer`, `explain`: the user types; the grader answers with a suggested rating and feedback.

### 8.3 Rating

The user confirms a rating (again, hard, good, easy), pre-selected with the grader's suggestion.
`POST /study/cards/{id}/reviews { answer?, rating, suggestedRating?, durationMs }` stores the review,
runs the topic's method and returns the next due date. On `again`, the screen shows the source excerpt
(the card's blocks, with a link to the page): the "let's go over this again" moment.

### 8.4 Undo

The last review of the session can be undone: it gets `undone_at`, and the card's schedule is rebuilt by
replaying the log.

---

## 9. Reminders (E4)

- A daily reminder at the time set in the settings, in the user's time zone, through Channels
  (`NotifyUserRequested`, category `study-due`): "12 cards to review today". Not sent when nothing is
  due. Quiet hours and channel choice are Channels' own.
- Answering cards from Telegram is a later idea (§13).

---

## 10. Screens

Mobile first: the review screen is the one used on the iPhone app.

| Route | Screen |
|---|---|
| `/study` | Today: due count per topic, "Start" (all topics) or per topic, streak of days studied |
| `/study/review?topicId=` | The review session, one card at a time, full height on phones |
| `/study/topics` | Topics list (table pattern from DESIGN.md) |
| `/study/topics/:id` | Topic: tabs Cards, Sources, Settings; "N pages changed" banner |
| `/study/topics/:id/drafts` | Generated drafts to accept, edit or discard |
| `/study/settings` | Reminder and default limits |

Menu: a "Estudos" group with Today and Topics. The command search (Ctrl K) gets "Start review".

---

## 11. Permissions, flags and MCP

- Permissions: `study.topics.{read,create,update,delete}`, `study.cards.{read,create,update,delete}`,
  `study.reviews.{read,create}`. The member role gets `study.*` through an Admin migration, like Goals.
- Module flag `study`; AI actions also need `assistant.commands.run` and an enabled Assistant profile,
  as in Notes.
- **Everything through MCP**: each step ships its tools (`study_list_topics`, `study_create_topic`,
  `study_add_source`, `study_list_cards`, `study_create_card`, `study_update_card`, `study_get_today`,
  `study_answer_card`, `study_generate_cards`, …) and a `pandora_guide` topic.

---

## 12. Steps

| Step | What | Done when |
|---|---|---|
| **E1** | Module skeleton, topics, sources (folder and page through `INoteStudySource`), manual cards of the four kinds, `self` and `exact` graders, FSRS, Today and the review session, undo, MCP tools | The user creates a topic from a Notes folder, writes cards by hand, and reviews them for days with due dates moving as FSRS says; a method can be switched by replaying the log (tested with a second, test-only method) |
| **E2** | AI card generation from pages, drafts screen, changed-page banner | A page becomes a set of draft cards; accepted ones enter the queue; editing the page shows it as changed |
| **E3** | `ai` grader for `short-answer` and `explain`, feedback on screen, source excerpt on `again` | A typed answer gets a suggested rating and feedback; a provider failure falls back to self-rating |
| **E4** | Daily reminder through Channels, settings screen | The reminder arrives at the set time on the user's channels, and not on days with nothing due |
| **E5** | Topic tree and trails: status per topic, AI suggestion of the next topic and a first draft page in Notes | The user sees their gaps as a tree with progress and can start a new topic from a suggestion |

Each step updates the module's stable docs (`docs/modules/study`) and is a PR to `dev`.

---

## 13. Later ideas (not in E1–E5)

- Fitting FSRS parameters to the user's own log; more methods (fixed intervals, Leitner).
- Tags as a source kind.
- Answering cards from Telegram.
- Images and diagrams in cards (a Notes image or a Whiteboards picture).
- Anki import and export.
- Statistics: retention by topic, forecast of reviews per day.

---

## 14. Testing

- **Schedulers:** FSRS against the reference implementation's values for known review sequences;
  replay gives the same state as the live path; switching methods and back is lossless.
- **Kinds and graders:** validation of each kind's content; `ForReview` never leaks the answer; `exact`
  normalization; `ai` parsing of good, bad and failing provider answers (fake `ITextCompletion`).
- **Today:** limits, ordering, interleaving, undo.
- **Sources:** folder with and without subfolders, new pages showing up, missing and unavailable pages,
  changed-page detection (fake `INoteStudySource`).
- **API and MCP:** integration tests like the other modules; front end tests for the review session.
