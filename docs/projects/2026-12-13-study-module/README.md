# Study module

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** E5 built (E4 committed). Started 2026-12-13.

## Goal

Help the user learn and keep what they learn: study material as Notes pages, grouped into topics,
turned into cards that come back over time by spaced repetition, with AI to propose cards and grade
written answers.

## Decisions

- Name **Study** ("Estudos"), over `Learning` ("Aprendizado").
- **Notes owns the content.** Study only references pages and folders; pages are created in Notes, in
  the space and folder the user picks (a suggested "Estudos" space, never locked).
- **A topic's sources decide what is read**: Notes folders (pages added later included) or single pages.
  Tags may come later.
- **FSRS first, not FSRS only.** Review method, card kind and grader are extension points chosen by key;
  the method is set per topic and can be switched by replaying the append-only review log.
- Four card kinds to start: question and answer, multiple choice, short answer, explain in your own words.
- **AI proposes, the user decides**: generated cards are drafts; AI grades are suggestions the user confirms.
- AI goes through the Assistant's `ITextCompletion`; reminders through Channels.

## Steps

| Step | What | State |
|---|---|---|
| E1 | Topics, sources, manual cards, FSRS, Today and the review session, MCP | built |
| E2 | AI card generation from pages, drafts, changed pages | built |
| E3 | AI grading of written answers, source excerpt on a miss | built |
| E4 | Daily reminder through Channels, settings | built |
| E5 | Topic tree and trails, suggested next topics | built |

## Notes from E1

- The Notes port is one read call (`ReadAsync`); page text comes with E2 (spec §5.2).
- Short answer and explain use `exact` and `self` until the `ai` grader arrives in E3.
- Switching a topic's method always replays the whole log; `stu006`/`stu007` (generation runs, page
  versions) wait for E2.

## Notes from E2

- Long pages are split at headings in Study (§7); Notes' page summary refuses pages over 32,000
  characters rather than splitting them, so the spec's "as Notes does" was wrong and is fixed.
- A page counts as seen only when cards are generated from it or the user marks it as seen (decision:
  editing or reviewing a card of the page does not).
- After generating, the screen opens the topic's drafts.
- The changed-pages banner offers "generate from the changes" and "mark as seen"; opening the cards of a
  single page waits for a page filter on the Cards tab.
- `stu007_settings` waits for E4, which is the first step that needs it.

## Notes from E3

- Short answer tries an exact match first and calls the Assistant only on a miss (decision).
- The excerpt on `again` is the card's blocks; a card written by hand shows only the page link
  (decision). Picking blocks for hand-written cards with the AI is left out.
- When the grader fails, the screen says so and the user rates alone (decision); `check` carries
  `graderFailed`.
- The grader key `ai` now applies to every short answer and explain card whose grader was not set,
  including those made before E3.
- `StudyCatalog` became scoped, because the `ai` grader uses the Assistant per request.

## Notes from E4

- The default limits in the settings only fill a new topic's limits; existing topics keep theirs and
  there is no "follow the settings" option (decision).
- The reminder counts today's session (the Today number) and starts off, at 08:00 (decision).
- A reminder missed by more than 30 minutes (the Goals grace) skips the day (decision).
- The category is `study.reminder`, following `goals.reminder`, instead of the spec's `study-due`.
- Study got its own outbox table and relay, and an `Infrastructure` project for the sweep, like Goals.
- The settings screen saves each change at once, one save after another, so quick changes reach the
  server in order.

## Notes from E5

- A topic's status is computed from its cards, not set by the user: no cards means "to study" (a gap),
  otherwise mastery is the share of cards with an interval of 21 days or more (decision).
- Suggestions start from a topic (its subtopics) or from the whole tree (decision); they create nothing.
- Accepting a suggestion creates the topic under its parent and, with a box ticked by default, a starter
  page written by the AI in the folder picked, which becomes the topic's source (decision).
- The tree lives on the Topics screen and the topic form has a parent picker; no separate "Trails" screen
  (decision).
- Notes reads only line starts as markdown, so the starter page instruction asks for headings and lists
  and no inline marks (found in the browser: `**` showed as text).
- The topic form now starts from the settings' default limits; in E4 it still filled 10 and 100 itself.

## Outcome

Filled when done.
