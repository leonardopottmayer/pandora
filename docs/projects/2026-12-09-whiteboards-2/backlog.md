# Whiteboards 2 — backlog

[Whiteboards 2](README.md) · [Português](backlog.pt-BR.md)

What the board has after the first project (Q1–Q7), what is missing and what stays out, from a survey of the paid
whiteboards checked against the code on 2026-12-09. Sizes: S small, M medium, L large. The step is where it is
planned.

## Already there

Sticky notes and five basic shapes; rich text; connectors (straight, curved, elbow; arrows, UML and crow's foot ends;
labels); frames, groups, swimlanes; align, distribute, snapping with guides, order; system clipboard and duplicate;
images; pen and eraser; minimap; export PNG / SVG / PDF; present mode; templates (built-in and the user's); shape
libraries (flowchart, org chart, mind map, BPMN, UML, ER) with sections; the board's picture; 15 MCP tools.

## Missing

| Group | Feature | Size | Step |
|---|---|---|---|
| Everyday basics | Free text item (tool T) | M | W1 |
| | More basic shapes: star, arrows, pentagon, hexagon, octagon, parallelogram, trapezoid, cylinder, cloud, cross, speech bubble, braces, chevron | S | W1 |
| | Lock an item | S | W1 |
| | Opacity of fill and border | S | W1 |
| | Vertical text alignment | S | W1 |
| | Font family | S | W1 |
| | Copy and paste style | S | W1 |
| | Sticky text that shrinks to fit; sticky sizes S / M / L, square or wide | S–M | W1 |
| | Width and height shown while resizing | S | W1 |
| | Frame presets: A4, Letter, 16:9, 4:3, 1:1, phone, tablet, desktop | S | W1 |
| | Board background color and initial view | S | W1 |
| | Swap a connector's ends | S | W1 |
| Faster connecting | Quick add: a selected item shows a dot on each side; hovering previews a copy, a click creates it connected and in text editing | M | W2 |
| | Bending a connector by hand (`points`) | M | W2 |
| | Line jumps where connectors cross | M | W2 |
| Mind maps | `Tab` adds a child, `Enter` a sibling; automatic layout (right, both sides, tree down); collapse a branch with a count; a color per branch | L | W3 |
| | The same tree layout for org charts and work breakdowns | M | W3 |
| System design | General icons and technology logos from open-license sets (license recorded per set) | M | W4 |
| | Shape libraries: data flow (Yourdon and Gane-Sarson), value stream, AI agents (agent, model, memory, prompt, tool, vector store) | S–M | W4 |
| | Templates for the missing diagram kinds: Venn, fishbone, T-chart, decision tree, concept map, data flow, cloud architecture | S each | W4 |
| Big boards | Find on the board (Ctrl F) | M | W5 |
| | Link to an item; a link from an item to another item or frame | M | W5 |
| | Layers: hide and lock a set of items | M–L | W5 |
| | The board as a list (read in order; accessibility; agents) | M | W5 |
| | Board backup: export and import the document as a file | S | W5 |
| Structured items | Code block with syntax highlighting (highlight.js; Notes has none to reuse) | M | W6 |
| | Grid: a titled table of cells | M | W6 |
| | Flip card: two sides and a flip button | S | W6 |
| Pandora only | A Notes page, an Agenda task or a Projects item, live on a board, through the web host (the backend module keeps no dependency) | L | W7, skipped |
| Safety | Version history of a board | L | W8 |

## Out

| Feature | Why |
|---|---|
| Comments, cursors, presence, voting, timer, reactions, sharing | Real-time collaboration is out of the module for now |
| AI inside the board (prompt bar, create diagram from text, translate) | Agents already draw through MCP |
| Live audience activities, recorded walkthroughs, prototypes, stickers and GIFs | Not what the board is for here |
| Records shown as table / kanban / timeline / matrix | Projects and the planned Databases module do it; a board showing their data was W7, skipped |
| Diagrams from code (Mermaid) | Postponed: no Mermaid in Pandora for now |
| Item metadata (created by, changed by), tags, show author | One user per board; worth it only with collaboration |
| Smart drawing (strokes become shapes), highlighter, lasso | Maybe later; no demand yet |
