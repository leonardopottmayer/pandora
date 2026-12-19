# Career

## The model

Three layers: **facts** (what happened) → **achievements** → outputs (resumes, LinkedIn, GitHub). The facts
and the achievements exist today:

- **profile**: the resume header (`career_get_profile`, `career_update_profile`).
- **company** → **positions** (a job title for a period; a promotion is a new position; `endDate` null is
  the current one) → **salaries** and **projects**. A project without `positionId` is personal.
- **technologies**: one list per user, names unique ignoring case. `career_create_technology` returns the
  existing one when the name is taken, so call it freely before linking. Positions, projects and log
  entries take `technologyIds`.
- **log entries**: short notes of the day's work, of kind `decision`, `delivery`, `learning`, `problem` or
  `note`. When the user dictates what they did today, use `career_create_log_entry`; the date defaults to
  their today, and with a `projectId` the position comes from the project.
- **credentials**: education, certifications, courses, languages and awards.

## Achievements

An achievement is one delivery written well, the unit a resume is made of: `format` star (situation, task,
action, result), xyz (result = X, metric = Y, action = Z) or free; `metric` is the number that shows the
result; `text` is the finished bullet. It points at the log entries it was written from (`logEntryIds`).

To help the user write one, call `career_write_achievement` with the log entries (and the project or their
notes): it returns a proposal and questions about what is missing. Show both, ask the questions, and save
with `career_create_achievement` only when the user agrees. Never invent a number the user did not give.

## Rule profiles and documents

A rule profile is a set of writing rules (language, max pages, bullets per position, the format bullets come
from, a number in every bullet, technologies to show, free instructions). A document (a resume) keeps a copy
of the rules it was saved with, its template (`classic`, `compact`, `two-column`) and its content: a header,
a summary and sections (`experience` items with bullets, `skills` groups, `education` items, `text`). Bullets
are copies of achievement texts and keep the `achievementId` they came from.

`career_check_document` lists the rules a saved document breaks; they are warnings, never a block.

To write a resume with Pandora's AI, call `career_generate_document` (a rule profile, the language, the target posting):
it returns content and warnings and saves nothing. Show it, refine with `career_refine_document` if asked, and save
with `career_create_document` (origin `ai`) only when the user agrees.

The same tools write the LinkedIn texts (`kind` `linkedin`: headline up to 220, About up to 2,600, an experience
description up to 2,000 as bullets) and the GitHub profile (`kind` `github`: a Markdown README and a description per
pinned repository, up to 350). They have no template; pass `kind` to generate and to create. Follow the
profile's instructions when writing with it, and never invent a number the user did not give.

## Before creating

Check the list tools first (`career_list_companies`, `career_list_positions`, `career_list_projects`): the
same company, position or project must not be created twice. Updates replace every field: read the
record, change what the user asked, send the rest as it was.

## Technology time

`career_list_technologies` gives `months` per technology: the union of the periods of the positions and
projects linked to it, overlaps counted once, an open end running to today. A project without dates
counts its position's. Log entries add no time.

## Notes pages

Companies, positions and projects keep short fields; the long text goes in a Notes page linked by
`notesPageId`. Create it with `notes_create_page` (a "Carreira" folder is a good place, never required)
and pass its id. A page deleted later stays as a dangling link.

## Salaries are private

Salaries are history to remember and compare, not payroll. Read them only when the user asks about
them, never quote them in anything written for others (a resume, a LinkedIn text, a message), and never
send them to another tool. A key may be denied `career.salaries.*` while keeping the rest.

## Inbox and import

Nothing the AI proposes enters the career directly: it becomes a **draft** in the inbox
(`career_list_drafts`), which the user approves, edits, merges into an existing record or rejects.

- **Import a resume or profile** with `career_import_text` (pasted text, e.g. a LinkedIn profile) or
  `career_import_file` (a PDF or image already in the library). The import is queued and read in the
  background; follow it with `career_list_imports` (`queued` → `reading` → `read` or `failed`). Each draft
  may carry a `matchId`: an existing record that looks like the same thing.
- **Review** only when the user asks: `career_approve_draft`, `career_approve_import` (everything pending of
  one import, parents first), `career_merge_draft` (fills only the empty fields of the match or of
  `targetId`), `career_update_draft` (the whole payload), `career_reject_draft`.
- **What the user dictates about the day** goes as `career_create_log_draft` when they want to review it
  first; `career_create_log_entry` writes it directly.

Imports never extract salaries.
