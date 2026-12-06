# Goals — Product Plan

[Goals module](../README.md) · [Português](../pt-BR/product-plan.md)

> **Status:** designed with the user on 2026-12-03 (clickable prototype approved the same day).
> **G1, G2 and G3 are built**; G4 was postponed by the user on 2026-12-05 (no value for now).

## Purpose

One place for everything the user wants to measure: drink 3 L of water a day, study 5 hours a week,
train 4 times a week, weigh 78 kg by June, invest R$ 2,000 a month, spend at most R$ 600 a month on
delivery. Every one of them is the same thing: **a number, a rule and a period**. The number comes from
the user (a log entry) or, from G2 on, from another module.

## Decisions

| Topic | Decision |
|---|---|
| Where it lives | **A module of its own** (Goals), which reads the other modules through their `Abstractions` ports. |
| Finances budgets | **Goals shows the budgets as goals, without a copy.** A "spend at most R$ X a month on a category" goal is a Finances budget (G2). |
| Reminders | **Channels (Telegram)**, with buttons that log straight away ("+500 ml"), and only while the goal is not met (G3). |
| First delivery | **G1: manual goals** (the five kinds), the Today panel and the goal detail. Then Finances (G2), then reminders and the Assistant (G3). |

## Concepts

- **Goal**: what is measured (its *kind*), how it is judged (*rule* and *target*) and over what time
  (*period*, or a *deadline*). A goal is archived, not deleted, when the user stops following it; delete
  exists for mistakes.
- **Entry**: one value on one day, with an optional time and note. Any day up to today: forgetting to
  log yesterday is normal.
- **Target period**: the target valid from a date on. Changing the target never changes the past.

### Two shapes

| Shape | Behaves | Examples |
|---|---|---|
| `recurring` | Starts over every period: `day`, `week`, `month`, `quarter`, `year`. Has a pace, a streak and a history per period. | 3 L of water a day; 5 h of study a week |
| `deadline` | Never starts over: reach a value by a date. Shows the trend, the projected date and how much is needed per month. | Weigh 78 kg by June; read 24 books in 2027 |

### Five kinds

| Kind | In a period it counts as | Entry value |
|---|---|---|
| `quantity` | the sum | any positive number, in the goal's unit (L, pages, km) |
| `duration` | the sum | minutes |
| `check` | the days with an entry | none (one entry per day) |
| `value` | the last entry | any positive number (kg, %) |
| `scale` | the average | 1 to 5 |

### Rules

| Rule | Shape | Met when |
|---|---|---|
| `at-least` | recurring | value ≥ target |
| `at-most` | recurring | value ≤ target |
| `between` | recurring | target ≤ value ≤ target max |
| `reach` | deadline | the value got to the target (up or down, from where it started) |

## Rules

| # | Rule | Why |
|---|---|---|
| GO-1 | A **recurring** goal has a period and the rule `at-least`, `at-most` or `between`; a **deadline** goal has a deadline after its start, the rule `reach`, and no period. `between` needs target max > target. | The two shapes do not mix. |
| GO-2 | Kind, shape, rule and period **do not change** after creation. Name, unit, color, icon, weekdays, pace, display, deadline and target do. | Changing what is measured would make the history mean something else. A different goal is a new goal. |
| GO-3 | `check` takes **one entry per day**; `scale` takes integers 1–5; the other kinds take values > 0. Entries go on any day up to the user's today (their time zone). | A day is done or not; a scale is a scale. |
| GO-4 | **Target periods**: changing the target writes a period that starts on the first day of the current goal period. A past period is judged by the target valid on its first day (the first target when it started before all of them). | The past keeps the goal it had (like the budgets' OR-6). |
| GO-5 | **Weekdays** (daily goals only): a day that does not count is neither met nor missed, and does not break the streak. | "Monday to Friday" goals. |
| GO-6 | **Pace** (week and longer, when on): expected = target × days elapsed including today ÷ days in the period. Only the sums (`quantity`, `duration`, `check`) have a pace: a last value or an average is not spread over the days. A daily goal has no pace. Off, the goal only says how much is left. | The budgets' OR-5. Off is for what happens at once, like the payday contribution. |
| GO-7 | **Status** of the current period. `at-least`: met → *Met*; at or above the pace → *On pace*; below → *Behind*; no pace → *Open*. `at-most`: above the target → *Over*; from 80% → *Near the limit*; above the pace → *Above pace*; else → *Within*. `between`: above max → *Above range*; inside → *In range*; below → *Below range*. | The same colors as the budgets: green, yellow from 80%, red over. |
| GO-8 | **Streak**: met periods in a row, counted back from the last closed period, plus the current one when it is already met (`at-least` and `between` only: an `at-most` period can still break). Periods before the goal's start are not counted. | A current `at-most` month is not won until it ends. |
| GO-9 | **Deadline**: the start is the first entry for `value` (0 for the sums); the trend is the least-squares line over the entries (running total for sums); *Reached*, *On pace* (projected date ≤ deadline), *Behind*, *Deadline passed*, or *No trend* with fewer than two entries. `scale` has no deadline shape. | A weight goes down, a total goes up; the same formula works both ways. |

The period math, the status, the pace, the streak and the projection are computed in the frontend
(`client-web/src/modules/goals/lib/goals.ts`) from the goals and their entries, like the calculator.
The backend keeps the data and enforces GO-1 to GO-4.

## Data model (G1)

Schema `goals`, prefix `goa`.

`goa001_goal`

| Column | Type | Note |
|---|---|---|
| `id`, `user_id` | uuid | |
| `name` | varchar(80) | |
| `kind` | varchar(20) | `quantity`, `duration`, `check`, `value`, `scale` |
| `shape` | varchar(20) | `recurring`, `deadline` |
| `rule` | varchar(20) | `at-least`, `at-most`, `between`, `reach` |
| `period` | varchar(20) null | `day`, `week`, `month`, `quarter`, `year`; null for a deadline |
| `unit` | varchar(20) null | `quantity` and `value` only |
| `color` | char(7) null | `#rrggbb` |
| `icon` | varchar(30) null | an icon key of the frontend |
| `weekdays` | smallint | bit 0 = Monday … bit 6 = Sunday; 127 = every day |
| `pace` | boolean | |
| `display` | varchar(20) | `ring`, `bar`, `number`, `streak` |
| `starts_on` | date | the user's today when it was created |
| `deadline` | date null | deadline goals only |
| `archived_at`, `created_at`, `updated_at` | timestamptz | |

`goa002_goal_target`: `id`, `goal_id` (fk, cascade), `starts_on` date, `target` numeric(18,4),
`target_max` numeric(18,4) null; unique `(goal_id, starts_on)`.

`goa003_entry`: `id`, `goal_id` (fk, cascade), `user_id`, `occurred_on` date, `occurred_at` time null,
`value` numeric(18,4), `note` varchar(200) null, `created_at`; index `(user_id, occurred_on)`.

## API (G1)

All under `api/v1/goals`, for the authenticated user.

| Method | Route | What |
|---|---|---|
| GET | `/goals?archived=false` | The goals, each with its target periods |
| POST | `/goals` | Create (GO-1, GO-3) |
| PUT | `/goals/{id}` | Change what GO-2 allows; a new target goes in from `targetFrom` (GO-4) |
| POST | `/goals/{id}/archive`, `/goals/{id}/unarchive` | |
| DELETE | `/goals/{id}` | Deletes the goal and its entries |
| GET | `/goals/entries?from=&to=&goalId=` | Entries in a date range, optionally of one goal |
| POST | `/goals/{id}/entries` | Log an entry (GO-3) |
| DELETE | `/goals/{id}/entries/{entryId}` | |

Permissions: `goals.goals.{read,create,update,delete}` and `goals.entries.{read,create,delete}`, under
the `goals` feature flag. The Admin `member` role gets `goals.*` through a migration.

## Screens (G1)

- **Today** (`/goals`): the goals grouped by period (today, this week, this month, this quarter, this
  year, with a deadline), each as a card in its display (ring, bar, number, streak; a weekly `check`
  shows the week's days), with quick buttons for its kind, and a notice when yesterday was left blank on
  a daily goal that counts that day (a weekly goal is not logged every day, so it gets none).
- **Goal** (`/goals/:id`): figures, the history as bars, calendar (daily goals) or trend, the deadline
  chart with the projection, the entries of the current period (or the last ones) with delete, and
  "log on another day".
- **New / edit goal**: a modal in blocks (what to measure, the rule, the period or deadline, how to
  show it) with a live sentence ("At least 3 L a day, Monday to Friday").
- **All goals** (`/goals/all`): a table, including archived ones.

## G2 — Goals from Finances

> Designed with the user on 2026-12-05.

A goal may have a **source**: its number comes from Finances, not from entries. The user picks the
source when creating the goal; it fills in and locks the kind, shape, rule and period, while name, icon,
color and display stay free.

| Source | The user picks | The goal | Target |
|---|---|---|---|
| `manual` | — | As in G1 | The user's |
| `budget` | A budget's category and currency | `quantity`, recurring, `at-most`, monthly | **The budget's** (no copy) |
| `contributions` | A currency | `quantity`, recurring `at-least` (any period) or deadline `reach` (running total) | The user's |
| `balance` | An account; its currency | `value`, deadline, `reach` | The user's |

### G2 decisions

| Topic | Decision |
|---|---|
| Sources | All three: budget, contributions and account balance. |
| Where the numbers are computed | **In the backend.** Goals reads Finances through the `IGoalSourceReader` port (in `Finances.Abstractions/Ports`) and returns computed entries; the front's `lib/goals.ts` does not change. G3 (reminders "only while not met") reuses it. |
| Budgets in Goals | **The user picks** which become goals; the goal keeps only the link. |
| Currency | **The source's**: a budget and an account have their own; contributions, the one picked. Currencies never add up (GR-9). |
| Contribution | **Gross**: only `investment-contribution`; a redemption does not subtract. The goal is the habit of investing. |
| Balance | **One account** (a summed net worth comes later). |

### G2 rules

| # | Rule | Why |
|---|---|---|
| GO-10 | The **source** and what it points to (category, currency, account) **do not change** after creation. A goal with a source **takes no entries** and has no weekdays. | Like GO-2: another source is another goal. |
| GO-11 | **Budget**: each day's value is the budget's spending (OR-2, OR-3: a child adds to its parent, a refund subtracts). Each month's target is the budget's amount for that month (OR-6), returned as target periods; a month without a budget has no target and the goal shows *No budget*. The pace is OR-5, which is GO-6. | The same number on both screens, with no copy to go stale. |
| GO-12 | **Contributions**: each day's value is the sum of contributions (`investment-contribution`) in the currency, across all accounts. | Investing is the habit; a redemption is another decision. |
| GO-13 | **Balance**: one entry per month end (posted balance on the last day) and one today with the account's total (posted + open positions, INV-7). | Today's number matches the accounts screen; a monthly history is enough for the trend. |
| GO-14 | Without the Finances read permission the source uses (`finances.budgets.read`, `finances.investments.read`, `finances.accounts.read`), the goal comes with `sourceStatus = unavailable` and no entries, not an error. If the budget or account is gone, `missing`. | Losing Finances access does not break the Goals screen. |

### Data model (G2)

Migration `20261205120000-alter-table-goa001-goal-add-source`: `ALTER TABLE goa001_goal` adding `source` varchar(20) not null default `'manual'`,
`source_ref` uuid null (the budget's category or the account) and `currency` char(3) null. A budget goal
has no rows in `goa002`, and `ck_goa001_source` enforces the combination (its target comes from Finances); no goal with a source has rows in `goa003`.

### API (G2)

| Method | Route | What |
|---|---|---|
| GET | `/goals/sources` | The form's options: budgets (category, name, currency, current amount), accounts (id, name, currency) and the currencies with contributions |
| POST | `/goals` | Takes `source`, `sourceRef`, `currency` (GO-10); with `source = budget` the target is ignored |
| GET | `/goals` | Each goal carries `source`, `sourceRef`, `currency` and `sourceStatus` (`ok`, `unavailable`, `missing`); a budget goal carries the budget's periods in `targets` (a month without a budget has target 0) |
| GET | `/goals/entries` | Merges the computed entries of goals with a source (`computed: true`, with a throwaway `id`, not deletable) |
| POST | `/goals/{id}/entries` | Refuses a goal with a source (`Goals.SourceHasNoEntries`) |

### Screens (G2)

- **Form**: the first block is "Where the number comes from" (I log it, Budget, Contributions, Account
  balance); picking a source fills in and locks kind, shape, rule and period.
- **Card**: a "Finances" tag; the log button becomes "See in Finances"; amounts in the currency.
- **Detail**: the computed entries, read-only; "How it works" says where the number comes from.

## G3 — Reminders and the Assistant

> Designed with the user on 2026-12-05.

A manual goal can remind the user on Telegram at fixed times, with buttons that log right away, and the
Assistant logs and answers about goals. It reuses what Agenda already has: the background sweep,
`NotifyUserRequested` with buttons, and `InboundInteractionReceived` coming back.

### G3 decisions

| Topic | Decision |
|---|---|
| When it reminds | **Fixed times per goal** (10:00, 14:00, 18:00), in the user's time zone. An interval ("every 2 h") is left out: it is a list of times. |
| Buttons | By kind; quantity and duration use **shortcuts the user sets per goal** (up to 3), which are also quick logs on the Today screen. |
| Finances goals | **No reminders in G3**: there is nothing to log. Progress notices come later. |
| Assistant | **Log and ask**: `log_goal_entry` and `goals_today`. Creating a goal by voice comes later. |

### G3 rules

| # | Rule | Why |
|---|---|---|
| GO-15 | A **manual** goal has 0 to 24 **reminder times** (hour and minute, in the user's time zone). A reminder goes out only on a day that counts (GO-5), between the goal's start and deadline, and never for an archived goal or one with a source (GO-10). | A reminder is for logging; a Finances goal has nothing to log. |
| GO-16 | The reminder **is skipped when the goal is already done**: `at-least` with the period's target met; the other rules (`at-most`, `between`, `reach`), with any entry today. | "Only while not met"; for a limit or a measure, logging today is the task. |
| GO-17 | A missed time (server down) still goes out up to **30 min** late; with several late, only the latest goes. Each time goes out once a day. | A 10:00 reminder at 15:00 does not help; three in a row annoy. |
| GO-18 | A manual `quantity` or `duration` goal has up to **3 shortcuts** (values > 0, in the goal's unit; minutes for duration). | The real amounts ("a glass", "a bottle"). |
| GO-19 | Reminder **buttons**: `check` → "Done"; `scale` → 1 to 5; `quantity`/`duration` → the shortcuts; `value` → none (the text asks for a reply with the number, which the Assistant logs). A tap logs on the user's today (GO-3); each button works once (Channels consumes it). The message says what is left on an `at-least` sum. | One tap, without opening the app. |

The "done" of GO-16 is computed in the backend for the current period only (sum, days or last value of
the period); streak and projection stay on the front.

### Data model (G3)

New migration `ALTER TABLE goa001_goal`:

| Column | Type | Note |
|---|---|---|
| `reminder_times` | time[] not null default `'{}'` | the times (GO-15) |
| `quick_values` | numeric(18,4)[] not null default `'{}'` | the shortcuts (GO-18) |
| `last_reminded_at` | timestamptz null | the slot of the last reminder sent (GO-17) |

Migrations `20261206120000-alter-table-goa001-goal-add-reminders` and `20261206120001-create-table-goals-tars-outbox-message` (Goals now publishes events, through the outbox); `ck_goa001_reminders` keeps up to 24 times (raised from 6 by `20261207120000-alter-table-goa001-goal-reminders-limit`), up to 3 shortcuts and neither on a goal with a source.

### Backend (G3)

- **Sweep**: `GoalReminderSweepBackgroundService`, every minute like Agenda's, finds the due times
  (GO-15 to GO-17) and publishes `NotifyUserRequested` in the `goals.reminder` category
  (`GoalsCategories`), with a `goals.reminder.due` template in Channels' `TemplateCatalog` (email and
  Telegram) and the GO-19 buttons.
- **Button**: `GoalInteractionHandler` handles `InboundInteractionReceived` owned by `goals` with a
  `goal|{id}|{value}` payload; it logs through `AddEntry`.
- The sweep lives in the new `Goals.Infrastructure` project (`Jobs/`), like Agenda's.
- **Assistant** (`AssistantDomain.Goals`, not shared with the model yet: results go only to the user):
  - `log_goal_entry`: the goal by name (manual and active only) and the value; confirms only when the
    name is ambiguous. Permission `goals.entries.create`.
  - `goals_today`: the goals that count today, with the period's value and the target, through the
    `GetToday` query (Finances goals included). Permission `goals.goals.read`.

### API (G3)

| Method | Route | What |
|---|---|---|
| POST, PUT | `/goals`, `/goals/{id}` | Accept `reminderTimes` (`["10:00","14:00"]`) and `quickValues` (GO-15, GO-18); refused on a goal with a source |
| GET | `/goals` | Each goal carries `reminderTimes` and `quickValues` |

### Screens (G3)

- **Form**: "Reminders" (up to 24 times) and "Shortcuts" (up to 3 values, `quantity` and `duration`
  only) blocks; hidden on a goal with a source.
- **Today**: the shortcuts become buttons ("+250 ml") on the card, next to log.
- **Detail**: "How it works" shows the times.

## Phases

| Phase | What | Status |
|---|---|---|
| **G1** | Manual goals (five kinds, two shapes), entries, Today, detail, form, archive | Built |
| **G2** | Goals from Finances: contributions, spending per category (budgets, without a copy), account balance; a goal with a source has no entries | Built |
| **G3** | Reminders through Channels (times, "only while not met", log buttons on Telegram); Assistant tool "log 500 ml of water" | Built |
| **G4** | Agenda (completed tasks) and Notes as sources; the goals' cards on the Home screen | Postponed |
