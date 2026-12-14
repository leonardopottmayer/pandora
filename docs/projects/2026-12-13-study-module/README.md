# Study module

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** E1 built (browser check pending). Started 2026-12-13.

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
| E2 | AI card generation from pages, drafts, changed pages | planned |
| E3 | AI grading of written answers, source excerpt on a miss | planned |
| E4 | Daily reminder through Channels, settings | planned |
| E5 | Topic tree and trails, suggested next topics | planned |

## Notes from E1

- The Notes port is one read call (`ReadAsync`); page text comes with E2 (spec §5.2).
- Short answer and explain use `exact` and `self` until the `ai` grader arrives in E3.
- Switching a topic's method always replays the whole log; `stu006`/`stu007` (generation runs, page
  versions) wait for E2.

## Outcome

Filled when done.
