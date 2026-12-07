# J7 — Assistant integration (contract)

The Assistant gets tools for work items, so "cria um bug no PAN: login falha com MFA" or "fecha o PAN-7" works by
voice or text. Written on 2026-12-07; first of the three J7 integrations (Assistant, Agenda, Notes).

## Privacy

A new assistant area, `AssistantDomain.Projects`, **not shared with the model** (like Goals): the model picks the
tool and fills its arguments from the user's words, but never reads titles, text or lists back. Each tool resolves
names (project, type, state, item) locally and answers the user directly. No migration in the Assistant module.

## Tools (`Projects.Application/Assistant`)

Each maps to existing use cases through the mediator; no business rule is repeated. Permissions are the use cases'.

| Tool | Arguments | Confirmation | Does |
|---|---|---|---|
| `create_work_item` | `title`; `project` (key or name; may be left out when the user has one active project); `type` (as said: "bug", "tarefa"; default: the first enabled type of the requirement level); `description`; `parent` (item key); `priority` (1–4) | WhenAmbiguous | `CreateItemCommand` in the type's first state |
| `list_work_items` | `project`; `type`; `scope`: `open` (default), `sprint` (items in an active sprint), `done` | Never | A numbered list (kind `work-item`) of up to 40 items: key, title, state |
| `update_work_item` | the item (`item`: key "PAN-12" or title words, or `ref`); `state` (a state name or a category word: todo, doing, done, removed); `title`; `priority` | WhenAmbiguous; targeted | `UpdateItemCommand` with the other fields kept; the workflow rules apply as in the UI |
| `comment_work_item` | the item (as above); `text` | WhenAmbiguous; targeted | `AddCommentCommand` |

- Text arguments are plain text, turned into block documents by `RichText.FromText` (as the MCP does).
- A state word maps to the first state of that category in the item's type; a state name wins over a category.
- Item names: a key (also an old key alias) goes straight to the item; words match titles among the open items of
  the named project (or all projects) with `ToolArguments.PickByTitle`.
- Not in J7: deleting items (the UI and the MCP do it), sprints and estimates by voice, assignees.

## Tests

Integration (like `GoalRemindersTests`): create by key and by project name, default type, a type by name; list open
and sprint; update the state by category and by name, a workflow refusal surfaces as a failure; comment; an unknown
project or item fails with a message in the user's language.
