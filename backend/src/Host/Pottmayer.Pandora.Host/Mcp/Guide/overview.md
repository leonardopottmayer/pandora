# Pandora: how the tools work

Pandora is one person's system: finances, agenda, notes, goals, news feeds (radar), email (communications), notifications
(channels) and connected accounts (integrations). Every tool acts as the key's owner and only on their data.

## Ids, not names

Arguments are ids. Find them with the `list` tools first: `agenda_list_task_lists` before
`agenda_create_task`, `finances_list_accounts` before `finances_create_transaction`,
`notes_list_spaces` before `notes_create_page`. There is no lookup by name.

## Values

- **Dates:** `YYYY-MM-DD`. **Instants:** ISO 8601 with an offset (`2026-12-06T14:00:00-03:00`).
- **Times of day** (`HH:mm`, reminders, quiet hours) are in the user's time zone.
- **Time zones:** IANA (`America/Sao_Paulo`); `null` uses the user's.
- **Money:** a positive decimal in the currency of the account or card; the kind says the direction
  (`expense`, `income`, `refund`...).
- **Choices** (kind, status, rule, period...): lowercase kebab-case, as each parameter lists them
  (`in-progress`, `at-least`, `investment-contribution`). Some results still echo PascalCase
  (`"status": "Done"`); compare case-insensitively.
- **Lists** page with `skip` and `take` where offered.

## Results and errors

- A tool answers with the record it read or changed, as JSON. Fields with no value come as `null`.
- A failed rule comes back as a tool error whose text is `Module.Code: message`
  (`Goals.NotFound: ...`). Read it and fix the call; do not retry unchanged.
- `Unknown tool` means the key may not use it (its permissions or a disabled feature), not a typo.
- Tools that delete or empty are marked destructive: confirm with the user first.

## Before writing

- `notes_update_page` replaces the whole document: read it with `notes_get_page`, change it, send all
  blocks back with their ids. To add text at the end, use `notes_append_to_page`.
- Read the topic of the area you write in: `pandora_guide("notes-blocks")` before building page
  content, `pandora_guide("finances-investments")` before positions and their movements.
