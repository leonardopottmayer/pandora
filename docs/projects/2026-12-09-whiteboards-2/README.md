# Whiteboards 2

[Projects](../README.md) · [Português](README.pt-BR.md)

> **Status:** planned. Started 2026-12-09.

## Goal

Make the [Whiteboards](../../modules/whiteboards/README.md) module faster to draw with and better for diagrams, after
[Whiteboards](../2026-12-06-whiteboards/README.md) (Q1–Q7). The list came from a survey of what the paid whiteboards
offer; each feature is designed and built our own way.

## Decisions

- **Same rules as the first project**: each step starts with its contract in `contracts/`, ships its MCP tools,
  and keeps the fluidity budget (60 fps on a 5,000-item board, opening under 1 s).
- **Ideas only, our own design.** No other product's icons, drawings, template content, names or look; icon and logo
  packs come from sources with open licenses, each recorded with its license.
- **Records with table / kanban / timeline views are out**: that is the job of Projects and the planned Databases
  module; a board may show their data one day, never hold its own.
- Still out: real-time collaboration, comments, voting, AI-generated diagrams, diagrams from code.

## Steps

| Step | What | State |
|---|---|---|
| W1 | Everyday polish: quick add from an item's sides (a click makes a connected copy), sticky text that shrinks to fit, copy and paste style, sizes while resizing, line jumps where connectors cross, bending a connector by hand (`points`) | planned |
| W2 | Mind maps that work: `Tab` adds a child, `Enter` a sibling, automatic layout (right, both sides, tree down), branches that collapse with a count and keep their color; the same tree layout for org charts and work breakdowns; MCP "add child" | planned |
| W3 | Icons for system design: technology logos and general icons from open-license sets, the official AWS, Azure and Google Cloud architecture icons under their terms; templates for the diagram kinds still missing (Venn, fishbone, T-chart, decision tree, concept map, data flow, cloud architecture) | planned |
| W4 | Big boards: layers (hide, lock), links to an item and between items, the board's initial view and background, version history (like Notes pages) | planned |
| W5 | Structured items: code block with highlighting, grid, flip card, a document item reusing the Notes blocks | planned |
| W6 | Stable docs | planned |

## Outcome

Filled when done.
