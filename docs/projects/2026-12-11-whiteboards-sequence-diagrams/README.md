# Whiteboards: sequence diagrams

[Projects](../README.md) · [Português](README.pt-BR.md)

**Status:** done (2026-12-11) on `feat/whiteboards-rebuild`.

UML sequence diagrams on a board: participants side by side, their lifelines down the board, messages between them in
order, activation bars, combined fragments (`alt`, `opt`, `loop`, `par`) and notes. One `sequence` item holds the
whole diagram and the board lays it out, so it always stays aligned and an agent writes it as plain data.

## Decisions (2026-12-11)

| # | Decision | Chosen |
|---|---|---|
| D1 | How a diagram is modelled | **One item**: participants, steps and fragments in its `data`; the board lays it out. Messages are not dragged by hand: their order changes in the panel. |
| D2 | First version | **Complete**: participant and actor; sync, async, reply and self messages; activations worked out; `alt`/`opt`/`loop`/`par` with labels and `else` branches; notes; a template in the `uml` pack. |
| D3 | Where it is edited | **Canvas + panel**, as database tables: names and texts on the board (Enter adds the next message), kinds, order and fragments in the side panel. |

## The item

```json
{ "type": "sequence", "x": 0, "y": 0, "w": 720, "h": 400,
  "data": {
    "participants": [{ "id": "user", "name": "User", "kind": "actor" }, { "id": "api", "name": "API" }],
    "steps": [
      { "id": "s1", "kind": "sync", "from": "user", "to": "api", "text": "POST /signin" },
      { "id": "s2", "kind": "reply", "from": "api", "to": "user", "text": "token" },
      { "id": "s3", "kind": "note", "from": "api", "text": "Tokens last 15 minutes" } ],
    "fragments": [{ "id": "f1", "kind": "opt", "label": "valid password", "from": "s1", "to": "s2" }],
    "style": { "fill": "blue", "fontSize": "m", "font": "sans" } } }
```

- `participants`: 1 to 20, each `{ id, name, kind }`; `kind` is `participant` (a box, the default) or `actor` (a
  stick figure). Ids are 1 to 40 letters, digits, `-` or `_`, unique in the item.
- `steps`: up to 200, in order. A message (`sync`, `async`, `reply`) goes `from` one participant `to` another or to
  itself; a `note` sits over `from`, or spans `from` to `to`. `text` is plain, up to 200 characters.
- `fragments`: up to 50, each `{ id, kind, label?, from, to, branches? }`: `kind` is `alt`, `opt`, `loop` or `par`;
  `from` and `to` are the first and last step it holds; `branches` (`alt` and `par`) are `{ step, label? }`, each
  starting a new part at a step after `from` and up to `to`.
- The width spreads the participants evenly; the height follows the steps.
- Activations are worked out: a `sync` message opens one on its target, the next `reply` from it closes the latest.

## Steps

| Step | What |
|---|---|
| S1 | Backend: the `sequence` type and its checks; tests; MCP guide. |
| S2 | Canvas: the drawing, the toolbar tool, names and texts edited in place, Enter adds a message. |
| S3 | Panel: participants, steps (kind, from, to, order) and fragments. |
| S4 | A "Sequence diagram" template in the `uml` pack, the stable docs and the browser check. |

## Outcome

S1–S4 built. A board opens a `sequence` item at the height its steps need, so a template or an agent need not get
`h` right. Docs changed: [overview](../../modules/whiteboards/en/overview.md#item-types),
[data model](../../modules/whiteboards/en/data-model.md),
[implementation status](../../modules/whiteboards/en/implementation-status.md).
