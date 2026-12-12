# Whiteboards: workshop templates (W2)

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11).

The second wave of [Miro parity](../2026-12-11-whiteboards-miro-parity/README.md): ready boards for meetings,
workshops, research, agile work and strategy, made only of items the board already has (frames, stickies, shapes,
text, tables, connectors, trees). No new item type and no change to the document format.

## Scope

| Pack (`key`) | Templates |
|---|---|
| Meetings and retrospectives (`meetings`) | Meeting agenda, meeting notes, team charter, icebreaker, kudos wall, start-stop-continue, 4Ls, rose-bud-thorn, sailboat, starfish, mad-sad-glad |
| Ideation (`ideation`) | Brainwriting 6-3-5, Crazy 8s, SCAMPER, lotus diagram, how-now-wow matrix, reverse brainstorm, affinity diagram, mood board, spider map, bubble map, circle map |
| Research and design (`research`) | Persona, empathy map, customer journey map, service blueprint, storyboard, user flow, sitemap, 5 whys, problem tree, usability test plan |
| Agile (`agile`) | Kanban board, sprint planning, PI planning board, daily stand-up, product backlog, user story map, product roadmap, lean canvas, definition of done |
| Strategy (`strategy`) | SWOT, business model canvas, OKRs, OGSM, Ansoff matrix, impact-effort matrix, Eisenhower matrix, RACI, risk matrix, stakeholder map, decision matrix, gap analysis, KPI tree, strategy map, perceptual map, causal loop, OODA loop, fault tree, 5S |

The new-board gallery, now 84 system templates, gets a search box (name and pack) and a pack filter.

## Decisions

- **D1.** Five new template-only packs grouped by area, not one big pack: the pack filter then works as a category
  filter, and a pack can be granted or retired on its own later.
- **D2.** Template content is in English, like the earlier system templates.
- **D3.** Root cause analysis ships as a problem tree; the fishbone diagram already exists in `basic`.
- **D4.** Slide layouts and wireframe screens wait for slides (W5) and the wireframe pack (W3).

## Outcome

- Backend: five pack files in `SystemPacks/` (ids `…001a` to `…001e`), synced at startup like the others. The unit
  test that parses every system template covers the 60 new ones.
- Web: search and pack filter in the new-board gallery.
- Checked in the browser: the packs sync, the gallery shows all 84 previews, search and filter narrow it, and a board
  created from `meetings.sailboat` has its 11 items. Each new template's preview was looked at once.
