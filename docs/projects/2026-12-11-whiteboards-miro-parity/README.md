# Whiteboards: Miro parity

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** planned (2026-12-11). Nothing decided or built yet.

Everything Miro offers that Pandora Whiteboards does not, sorted into pieces of work, so we can pick the order. The
goal set by the user: bring over as much of Miro as we can — features, customization and every kind of diagram.

Sources: the [Miro research](../../../../miro-research/README.md) of 2026-12-09 (every shape pack, 1,225 diagram
templates) and a second pass on 2026-12-11 in Miro itself: the public template library's categories, the in-board
template gallery, the "+" tool list, the wireframe gallery. What the second pass collected is in the
[appendix](#appendix-collected-on-2026-12-11).

## Where we stand

| Area | Pandora today | Miro |
|---|---|---|
| Item types | sticky, text, shape, connector, frame, group, swimlane, image, pen, icon, code, grid, flip card, database table, sequence diagram, chart; trees and mind maps from any node | the same, plus tables/kanban/timeline/matrix (one data set, several views), document, slides, journey map, user card, people, wireframe components, stickers, embeds, Engage activities |
| Shapes | 98 in 10 packs (basic 21, flowchart 17, BPMN 13, UML 13, VSM 8, DFD 6, AI 6, ER 5, mind map 3, org 3) | 4,697 in 23 packs (flowchart 54, BPMN 71, UML 53, AWS 816, Azure 714, Cisco, GCP, Kubernetes…) |
| Icons | Lucide (2,181), Simple Icons logos (333) | general icons (482 in 64 themes), tech logos (404), the wireframe icons |
| Templates | 24 system templates, one per diagram type | 7,000+ in the public library (mostly community), about 150 of Miro's own in the board gallery |
| Board | find, minimap, present, export PNG/SVG/PDF, history, `?` shortcuts | also background color, initial view, object sizes while resizing, snapping, layers, links between items, copy/paste style, accessibility outline |

## What is missing

Effort: **S** a day or less, **M** a few days, **L** a project of its own (spec, steps).

### 1. Editing on the canvas

| Feature | Effort | Note |
|---|---|---|
| Quick add: dots on a selected item's sides; a click makes a connected copy and starts its text | M | The fastest way to draw a flow by hand |
| Snapping and alignment guides while dragging (edges, centers, equal spacing) | M | Today only rotation snaps (15°) |
| Size and position shown while resizing and moving | S | The size already shows while resizing |
| Copy and paste style | S | |
| Line jumps where connectors cross | S | `board.lineJumps` is already in the document |
| Board background color and initial view | S | Already in the document, not drawn |
| Links between items: a link to another item or frame that jumps there | S | Text links exist |
| Eraser, object eraser and lasso for the pen; a highlighter | S | |
| Smart drawing: a pen stroke becomes a shape | M | |
| Layers: named layers to hide and lock content | M | |
| Tags on sticky notes, item info (made and changed when) | S | |
| Sticky pad: many notes at once, one per line pasted | S | |
| Stickers and emoji as items | S | Needs an open set (OpenMoji, Twemoji) |
| Mind map: a toolbar tool and Miro's six layouts | S | We have three layouts (right, both sides, down) and no tool |

### 2. New item types

| Feature | Effort | Note |
|---|---|---|
| Records with views: table, kanban by status, timeline, 2×2 matrix | L | One data set, typed fields (text, number, select, date, person, tags); Miro's biggest "format" |
| Gantt: tasks with dates, bars on a time axis, dependencies, milestones | M | Could be the records' timeline view |
| Slides: frames as slides with speaker notes and slide layouts | M | Present mode walks frames already |
| Document on the board: a page with Notes' blocks | M | Reuses the Notes editor |
| Journey map: stages × lanes (actions, thoughts, emotion curve, pains) | M | A laid-out item like the sequence diagram |
| User story map: activities, steps, stories by release | M | |
| User card and people (a name and a picture) | S | |
| Wireframe components: screens, buttons, inputs, dropdowns, steppers, checkboxes, radios, toggles, sliders, text styles; and blocks (calendar, dialog, sign-in, table, carousel, tabs, footer, side nav, chat) | M | As a `wireframe` pack of shapes, plus a few laid-out blocks |
| Embeds (YouTube, Figma, web pages) | M | A live iframe item; needs a safe allow list |

### 3. Packs

| Pack | Effort | Note |
|---|---|---|
| More flowchart, BPMN and UML shapes (Miro has 54, 71 and 53) | M | Complete the notations: BPMN events/gateways/data, UML activity/component/deployment |
| Cloud: AWS, Azure, Google Cloud, Kubernetes | M | Each vendor publishes its icon set for architecture diagrams; check each license before shipping |
| Callouts, connectors and ER (Chen notation) | S | |
| General icons by theme (64 themes in Miro) | S | Lucide covers most; a theme index would help finding |
| Network (Cisco-style), electrical, process engineering | M | Niche; an open set first (draw.io's are Apache 2.0) |

### 4. Diagrams from code and files

| Feature | Effort | Note |
|---|---|---|
| Mermaid → board: flowchart, sequence, class, ER first | L | Q8/Q9 of the first project, postponed |
| draw.io import | L | |
| Diagram from text through the Assistant | M | The MCP tools can already write boards; a "describe it" box in the board would call them |

### 5. Templates (no new code)

Most of Miro's templates are boards made of stickies, shapes, frames, tables and text, which we have. About 60 are
worth shipping, by area:

- **Meetings and workshops:** meeting agenda, meeting notes, team charter, icebreakers, kudos wall.
- **Retrospectives:** start-stop-continue, 4Ls, rose-bud-thorn, sailboat, starfish, mad-sad-glad.
- **Ideation:** brainwriting, crazy 8s, SCAMPER, lotus diagram, how-now-wow matrix, reverse brainstorm, affinity
  diagram, mood board, spider, bubble and circle maps.
- **Research and design:** persona, empathy map, customer journey map, service blueprint, storyboard, user flow,
  sitemap, 5 whys, root cause, usability test plan.
- **Agile:** kanban, sprint planning, PI planning, daily stand-up, product backlog, user story map, product roadmap,
  lean canvas, definition of done.
- **Strategy:** SWOT, business model canvas, OKRs, OGSM, Ansoff matrix, impact-effort and priority matrices, RACI,
  risk matrix, stakeholder map, decision matrix, gap analysis, KPI tree, strategy map, perceptual map, causal loop,
  OODA loop, fault tree, 5S.
- **Presentations:** slide layouts (title, section, agenda, quote, metrics, timeline, team, three columns, image and
  text, matrix, Venn) once slides exist.
- **Wireframes:** mobile, tablet and desktop screens once the wireframe pack exists.

### 6. Fixes to what exists

- A tree's branch line goes missing while only the parent is in view.
- The pack grant screens in Admin wait for a paid pack; user packs have no upload.

### Left out

Needs several people on the board at once, which Pandora does not have: comments, reactions, voting, timer,
cursors, presence, Engage activities (polls, quizzes, word cloud), Talktrack, private mode, sharing. Miro's AI flows,
AI images and paid prototyping are also out.

## Proposed order

| Wave | What | Why first |
|---|---|---|
| W1 ([done](../2026-12-11-whiteboards-canvas-basics/README.md)) | Canvas basics: quick add, snapping and guides, sizes while resizing, copy/paste style, line jumps, background and initial view, links between items, pen eraser/lasso | Every diagram gets faster to draw; all S or M |
| W2 ([done](../2026-12-11-whiteboards-workshop-templates/README.md)) | Templates: the ~60 above that need no new item | Biggest visible jump for the least code |
| W3 ([done](../2026-12-11-whiteboards-packs/README.md)) | Packs: full flowchart/BPMN/UML, cloud (AWS, Azure, GCP, Kubernetes), wireframe components | Architecture and UI diagrams |
| W4 ([done](../2026-12-11-whiteboards-records/README.md)) | Records with views (table, kanban, timeline/Gantt, matrix) | Largest single piece; turns boards into planning tools |
| W5 ([done](../2026-12-11-whiteboards-formats/README.md)) | Slides, document, journey map, user story map, stickers, layers | Formats that build on W1–W4 |
| W6 ([done](../2026-12-11-whiteboards-import/README.md)) | Mermaid and draw.io import (diagram from free text left out) | Code and files in |

## Appendix: collected on 2026-12-11

**Public library categories** (miro.com/templates), sub-categories with template counts:

- Agile: daily stand-up 16, kanban 27, lean canvas 66, Six Sigma 21, PI planning 17, prioritization 98,
  retrospective 1,399, scrum 76, sprint planning 79, start-stop-continue 10, technology roadmap 7, user story 27,
  customer journey map 72, lean coffee 16, rose-bud-thorn 7, visual agile 24, agile coaching 33, maturity assessment 3.
- Meetings and workshops: digital events 23, icebreakers 848, meetings 211, project kickstart 18, roles and
  responsibilities 30, Talktrack 182, team building 885, team charter 289, workshops 594, year in review 9, kudos 9.
- Ideation: brain map 9, bubble map 5, circle map 20, mood board 33, spider diagram 21, thinking maps 28, vision
  boards 47.
- Research and design: 5 whys 11, branding 31, canvases 307, empathy map 55, FMEA 7, human-centered design 36,
  persona 106, position statement 14, RACI 9, RAID log 6, market research 112, root cause 37, service blueprint 48,
  storyboard 32, UX 532, creative brief 9, usability testing 12, user interview 12, heuristic evaluation 4, problem
  framing 9, design thinking 32, user flow 14, business model canvas 45.
- Strategy and planning: action plan 58, business case 14, business plan 39, calendar 94, change management 36,
  competitive analysis 17, cost-benefit 27, daily schedule 24, decision making 78, decision matrix 16, gap analysis
  31, goal setting 51, OKR 52, weekly planner 34, planning 214, priority matrix 86, problem statement 61, product
  roadmap 71, project charter 31, project plan 34, requirements 18, resource planning 46, risk assessment 38, roadmap
  71, SMART goals 32, stakeholder map 39, timeline 50, to-do list 31, flowchart 91, impact-effort 14, buyer persona
  27, SWOT 32, definition of done 8, strategy canvas 31, risk matrix 7.
- Product: vision 11, roadmap 71, discovery 12, canvas 37, launch 19, value proposition 11, backlog 7, threat
  modelling 11.
- Wireframing: mobile app 27, website 30, prototype 50, dashboards 4, landing pages 11, SaaS website 10.
- Diagramming: see [diagram-templates.md](../../../../miro-research/diagram-templates.md) (1,225 templates, 30 types).

**Board gallery, Miro's own** (first page of each use case): S.C.A.M.P.E.R., persona, mood board, "How might we",
live SWOT, customer journey map, touchpoint map, editorial calendar, concept map, storyboard, how-now-wow matrix,
lotus diagram, infographic, brand guidelines, feature audit, perceptual map, scenario mapping, PRD, UX project
canvas, startup canvas, fault tree, KPI tree, monthly budget, competitive analysis, causal loop, OODA loop, OGSM,
strategy map, 3C and 4C analysis, Ansoff matrix, opportunity canvas, 5S, fit-gap analysis, huddle board, pedigree
diagram, onion diagram, impact map, activity priority matrix, cloud reference architectures; 18 slide layouts (title,
section, agenda, quote, metrics, timeline, team, author, matrix, Venn, alignment scale, feedback, flip cards, three
icon columns, image and text); action plans (technical solution design, project tracking, UX research, Scrum
workspace, AI strategy, process design, org planning, cloud architecture).

**"+" tools:** unchanged since 2026-12-09.

**Wireframe gallery:** components — screens (mobile, tablet, desktop), text (title, heading, subtitle, paragraph,
label, caption), rectangle, oval, divider, buttons (solid, outline, rounded, link, each with an icon), inputs,
dropdowns, steppers, checkboxes, radios, toggles, sliders (solid, outline, rounded); 64 icon themes; advanced —
calendars, dialogs, sign-in (plain and social), verification, data table, candlestick chart, content and image
carousels, video, cards, lists (actions, settings, items), tabs, footers, sign-up footer, side navigation, chat.
