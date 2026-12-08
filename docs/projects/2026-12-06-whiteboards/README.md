# Whiteboards

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** in progress. Started 2026-12-06.

## Goal

A whiteboard of our own, as complete as the paid ones: infinite board, shapes, sticky notes, rich text,
connectors, frames, images, pen; every kind of diagram, by hand or from code; presentation, export,
templates; used by agents through MCP as much as by people.

## Decisions

- New module **Whiteboards** ("Quadros"), prefix `wbd`; not "Boards", which Projects uses.
- **May become a product of its own**, embedded in Pandora: the engine imports nothing from Pandora and
  talks to it through a host interface; the backend module depends on no other module.
- **Extensible**: item types, shapes and diagram kinds are registered, never `switch`ed on; a new one is
  one definition in one place, the same seam user plugins would use one day (not built).
- **From scratch on Canvas 2D**, no whiteboard library; the board is a JSON model the canvas only draws.
- **Agent first**: every step ships its MCP tools.
- **Rich text from the start**, reusing Notes' inline text runs.
- **Fluid**: 60 fps on a 5,000-item board, opening under 1 s; a step that misses the budget is not done.
- **Diagrams** by hand (shape libraries: flowchart, org chart, mind map, BPMN, UML, ER, swimlanes) and
  from code in Mermaid's syntax, one kind at a time, with our own C# parsers (no Mermaid library); MSAGL
  lays out graphs; it runs in the backend so MCP can use it.
- **Presentation**: frames are slides.
- Out for now: real-time collaboration, comments, voting, touch-first drawing, plugin loading.

## Steps

| Step | What | State |
|---|---|---|
| Q1 | Module, board list, engine basics (host interface, registries), shapes and sticky notes, selection, undo, autosave | planned |
| Q2 | Rich text | planned |
| Q3 | Connectors | planned |
| Q4 | Frames, groups, alignment, copy/paste | planned |
| Q5 | Images, pen, minimap | planned |
| Q6 | Export PNG/SVG/PDF, present mode, templates | planned |
| Q7 | Shape libraries | planned |
| Q8 | Code → board: flowchart | planned |
| Q9 | Code → board: more diagram kinds | planned |
| Q10 | OData sets | planned |
| Q11 | Stable docs | planned |

Each step also ships its MCP tools, and starts with its contract in [contracts/](contracts/) ([Q1](contracts/q1-contract.md)).

## Outcome

Filled when done.
