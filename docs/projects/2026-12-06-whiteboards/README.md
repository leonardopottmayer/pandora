# Whiteboards

[Projects](../README.md) · [Português](README.pt-BR.md) · [Spec](spec.md)

> **Status:** planned. Started 2026-12-06.

## Goal

A whiteboard of our own, as complete as the paid ones: infinite board, shapes, sticky notes, rich text,
connectors, frames, images, pen, export, templates; editable through MCP and generated from code.

## Decisions

- New module **Whiteboards** ("Quadros"), prefix `wbd`; not "Boards", which Projects uses.
- **From scratch on Canvas 2D**, no whiteboard library; the board is a JSON model the canvas only draws.
- **Rich text from the start**, reusing Notes' inline text runs.
- **Fluid**: 60 fps on a 5,000-item board, opening under 1 s; a step that misses the budget is not done.
- **Code → board** with Mermaid's flowchart syntax and our own C# parser (no Mermaid library), extras
  only through Mermaid's own mechanisms; MSAGL computes the layout; it runs in the backend so MCP can use
  it.
- Out for now: real-time collaboration, comments, presentation, voting, touch-first drawing.

## Steps

| Step | What | State |
|---|---|---|
| Q1 | Module, board list, engine basics, shapes and sticky notes, selection, undo, autosave | planned |
| Q2 | Rich text | planned |
| Q3 | Connectors | planned |
| Q4 | Frames, groups, alignment, copy/paste | planned |
| Q5 | Images, pen, minimap | planned |
| Q6 | Export PNG/SVG/PDF, templates | planned |
| Q7 | Code → board | planned |
| Q8 | MCP tools and OData sets | planned |
| Q9 | Stable docs | planned |

## Outcome

Filled when done.
