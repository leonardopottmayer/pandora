# Projects

[Documentation index](../README.md) · [Português](README.pt-BR.md)

One folder for each piece of work we plan and build: the spec, the decisions and any extra material.
A project folder is a **record of what was decided and done at that time**, not the description of how
Pandora works today. That is the job of the stable docs ([modules](../modules), [architecture](../architecture/en)),
which every project updates when it is done. A project from a year ago may no longer match the code;
the stable docs must.

## Projects

Oldest first.

| Started | Project | Status | Summary |
|---|---|---|---|
| 2026-12-06 | [MCP agent onboarding: the guide tool](2026-12-06-mcp-agent-onboarding/README.md) | done | `pandora_guide` MCP tool with topics, and server instructions pointing to it. |
| 2026-12-06 | [Internet exposure](2026-12-06-internet-exposure/README.md) | paused | Pandora reachable over HTTPS through a Cloudflare Tunnel (homelab phase 2); needed by OAuth for agents (P6). |
| 2026-12-06 | [OData (P3)](2026-12-06-odata/README.md) | planned | All user data read-only through OData under `/api/odata`, for Excel/Power BI and free queries; existing read permissions plus `identity.odata.read`. |
| 2026-12-06 | [Whiteboards](2026-12-06-whiteboards/README.md) | planned | Our own whiteboard from scratch on Canvas 2D: shapes, sticky notes, rich text, connectors, export; code → board in Mermaid flowchart syntax; MCP tools. |
| 2026-12-06 | [Projects module](2026-12-06-projects-module/README.md) | done | Work tracker like Azure Boards: projects, custom types and workflows, backlogs, sprints, boards with nested columns; J1–J6 and the J7 Assistant built. |
| 2026-12-11 | [Whiteboards: database tables](2026-12-11-whiteboards-db-tables/README.md) | done | Database modeling on a board: tables with typed columns and constraints, keys, checks, indexes, column-to-column relationships with crow's foot ends; a dialect per board. |
| 2026-12-11 | [Whiteboards: system templates](2026-12-11-whiteboards-system-templates/README.md) | done | 22 ready boards in the system packs, one per diagram type the board can draw, in the new-board gallery. |
| 2026-12-11 | [Whiteboards: sequence diagrams](2026-12-11-whiteboards-sequence-diagrams/README.md) | done | UML sequence diagrams as one laid-out item: participants, lifelines, messages, activations, fragments and notes. |
| 2026-12-11 | [Whiteboards: charts](2026-12-11-whiteboards-charts/README.md) | done | Column, bar, line, area, pie and donut charts as one item drawn from typed or pasted numbers. |
| 2026-12-11 | [Whiteboards: import (W6)](2026-12-11-whiteboards-import/README.md) | done | Mermaid flowchart, sequence, class and ER diagrams and draw.io files as board items, laid out with MSAGL; a dialog, an endpoint and an MCP tool. |
| 2026-12-11 | [Whiteboards: Miro parity](2026-12-11-whiteboards-miro-parity/README.md) | done | Everything Miro has that the boards lack, sorted into six waves: canvas basics, templates, packs, records with views, new formats, imports. |
| 2026-12-11 | [Whiteboards: canvas basics (W1)](2026-12-11-whiteboards-canvas-basics/README.md) | done | Quick add, snapping with guides, copy/paste style, line jumps, background and start view, links between items, pen modes. |
| 2026-12-11 | [Whiteboards: packs (W3)](2026-12-11-whiteboards-packs/README.md) | done | Fuller flowchart, BPMN and UML; a wireframe pack; AWS, Azure, Google Cloud and Kubernetes icon packs with a Cloud tab and one architecture template each. |
| 2026-12-11 | [Whiteboards: formats (W5)](2026-12-11-whiteboards-formats/README.md) | done | Layers, Twemoji stickers, `doc`, `slide`, `journey` and `storymap` items, speaker notes, a presentations pack. |
| 2026-12-11 | [Whiteboards: records with views (W4)](2026-12-11-whiteboards-records/README.md) | done | One `records` item shown as a table, kanban, timeline or 2×2 matrix; drags on the board; a side panel with paste from a spreadsheet; three templates. |
| 2026-12-11 | [Whiteboards: workshop templates (W2)](2026-12-11-whiteboards-workshop-templates/README.md) | done | 60 templates in five new packs (meetings and retrospectives, ideation, research, agile, strategy); gallery search and pack filter. |
| 2026-12-12 | [Whiteboards: organization](2026-12-12-whiteboards-organization/README.md) | done | Folders with subfolders for boards, gallery categories, thumbnails drawn on demand, the toolbar in groups. |
| 2026-12-13 | [Study module](2026-12-13-study-module/README.md) | planned | Notes pages grouped into topics become cards reviewed by spaced repetition (FSRS first, swappable), with AI to propose cards and grade answers. |
| 2026-12-15 | [Passkeys](2026-12-15-passkeys/README.md) | planned | Sign-in with a passkey (Face ID, Windows Hello, Bitwarden), suggested by the browser; WebAuthn in Tars for .NET and Node, abstractions plus library adapters; skips TOTP. |
| 2026-12-15 | [Library](2026-12-15-library/README.md) | in progress | One library in Files for every file Pandora keeps: folders, tags, search; Notes, Finances, Projects and Whiteboards reference library files instead of storing them; later a desktop copy to a disk. |
| 2026-12-16 | [Receipt reader](2026-12-16-receipt-reader/README.md) | in review | A receipt photo or PDF becomes a Finances inbox expense read by AI, with the receipt attached; automatic reading off by default, card from the last four digits, possible duplicates marked. |
| 2026-12-18 | [Career module](2026-12-18-career-module/README.md) | C1 built | Working life in one place (positions, salaries, projects, technologies, daily log) fed by AI imports and drafts; STAR/XYZ achievements; resumes, LinkedIn and GitHub texts under rule profiles, saved as documents. |
| 2026-12-19 | [Notification center](2026-12-19-notification-center/README.md) | N1 and N2 built | A bell with live notifications over SSE; long processes as one notification updated in place, with live steps on the screen that started them; the end also by email/Telegram. |
| 2026-12-19 | [Installed app (PWA)](2026-12-19-pwa/README.md) | P1 built | Pandora on the phone as an app: installable, no field zoom, a bottom bar with shortcuts the user picks, an app-shell service worker with a reload prompt; web push via Channels later. |
| 2026-12-20 | [Radar module](2026-12-20-radar-module/README.md) | planned | Radars with followed sources (YouTube, Medium, blogs, GitHub releases, news sites) and search topics; AI relevance and anti-slop quality scores; delivery right away, in a digest or only in the feed; extensible plugins. |
| 2026-12-29 | [Finances: collections](2026-12-29-finances-collections/README.md) | in review | A box for transactions (a trip, a renovation): any number of collections per transaction, bulk add, with spent, received and balance. |

## Conventions

### Folder name

`YYYY-MM-DD-<slug>`: the day the project started (when its spec was opened) and a short kebab-case
name, for example `2026-12-06-mcp-agent-onboarding`. The date keeps the folders in order; two projects
started on the same day sort by slug.

### Contents

```
YYYY-MM-DD-<slug>/
  README.md          summary: read this first
  README.pt-BR.md    its translation
  spec.md            the full spec: details, steps, acceptance
  spec.pt-BR.md      its translation
  adr/               only when a decision deserves its own record (English only)
    0001-<slug>.md
  assets/            prototypes, screenshots, sample files
```

Only `README.md` and its translation are required. A small project can keep everything in the README
and skip `spec.md`.

### README.md: the summary

Short enough to read in a minute. It condenses everything the project did, so nobody has to read the
spec to know what happened:

```markdown
# <Title>

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** planned | in progress | paused | done | dropped, with dates (started, finished).

## Goal
One or two sentences: what the user gets.

## Decisions
The few decisions that shaped it, one line each (link an ADR when there is one).

## Steps
The steps and their state (built in commit/PR …, skipped, postponed).

## Outcome
Filled when done: what was built, what was left out, and links to the stable docs it updated.
```

### spec.md: the details

Everything needed to build it: scope and out of scope, behavior, rules, data, API, steps with what
"done" means for each, and how it is tested. It is written before the work starts and kept as it was
decided; when the plan changes during the work, the change is recorded in the README's decisions.

### adr/: decision records

Only for a decision with real alternatives that someone will ask about later. One file each, numbered
inside the project: context, the options, the decision and its consequences.

### When a project is done

1. The stable docs describe the new behavior: the module's topic files (or its product plan), the
   architecture docs, [the documentation index](../README.md) and the module's status.
2. The project's README gets its **Outcome**, its status and the link to each stable doc it changed.
3. The index table above gets its status and summary.

The project folder is not updated after that.
