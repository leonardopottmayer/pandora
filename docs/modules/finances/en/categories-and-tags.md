# Categories & Tags

[← Back to index](../README.md) · Aggregates: `SystemCategory`, `UserCategory`, `Tag`, `TagLink` · Tables: `fin002`, `fin003`, `fin004`, `fin005`

---

## Categories

There are **two independent categorization dimensions** (design decision D5). A transaction can
carry a system category **and** a user category at the same time — analyses can cross both.

### System categories (`fin002_system_category`)

- **System-maintained, seeded, global** — identical for every user, with no `user_id`.
- **Hierarchical, 2 levels** (parent → child) via `parent_category_id`.
- Typed by `transaction_nature` (`expense` | `income`).
- Each has a globally unique `code`, plus `color`, `icon`, `display_order`, `is_active`, and
  `is_other` (the group's fallback child, e.g. "Other housing").
- Updated by migration without touching user data. `created_by NULL` marks seed rows.
- **Read-only to users** — exposed via `GET /categories/system` (tree; filter by `nature`,
  `includeInactive`). Read through `ISystemCategoryReader`; no behavior/aggregate.

The seed covers the common personal-finance taxonomy: expense groups (Housing, Food, Transport,
Health, Education, Personal Care, Family, Shopping, Entertainment, Travel, Financial Expenses,
Subscriptions, Work Expenses, Pets, …) and income groups (Primary Income, Investment Income, Sales
Income, Support Income, …), each with a set of children including an `is_other` fallback. Specific
system codes referenced by the app include `credit-card-payment` (used on statement payments).

Later migrations add more specific children, each placed before its group's catch-all:
Telecom (internet, mobile, landline), accounting, hosting and supplements (2026-06); and, from sorting
real card statements, foreign transaction tax (IOF) and statement refinancing under Financial
Expenses, AI tools, domains and security & privacy (VPN, password managers, antivirus) under
Subscriptions, bakery and beverages under Food, electronics accessories, repairs and watches &
jewelry under Shopping, music streaming and celebrations (graduations, birthdays, weddings) under
Entertainment, and discounts under Misc Income (2026-12). The `streaming` code was renamed "Video
Streaming" in place, so entries on it keep their meaning.

### User categories (`fin003_user_category`)

- Full CRUD, scoped to `user_id`.
- **Hierarchical, 2 levels**: a child cannot have a child; a child's `transaction_nature` must equal
  its parent's.
- Name unique per `(user_id, name, parent_category_id)`.
- **Non-destructive deactivation** (`is_active`): deactivating a category never breaks existing
  entries (the FK stays); it only disappears from *new* entries.
- API `/categories`: `GET` (list), `POST`, `PUT {id}`, `POST {id}/activate`, `POST {id}/deactivate`.

Audit: `category.created`, `category.updated`, `category.activated`, `category.deactivated`.

### Categories screen

The page follows the shared screen patterns: a heading and New category action, then My categories
and System categories tabs. Each tab preserves its own search, nature filter and expanded groups.
Search ignores accents and case, retains the parent of a matching child and opens matching groups;
a matching parent includes its children. Clear filters applies only to the current tab.

Both tabs use compact hierarchical rows, with nature below the name and a count including children
in the footer. Personal rows open editing and offer Edit and Activate/Deactivate in a named menu;
inactive categories appear only when requested and carry an Inactive tag. System rows are read-only.
The panel scrolls internally with a sticky header on desktop; phones use page scrolling without
horizontal overflow. Loading and empty states stay inside the panel.

The form puts name first, nature and optional parent side by side on wider screens, and display
order under More options (open for an existing nonzero order). Changing nature clears the chosen
parent. Nature and parent remain immutable after creation. API contracts and hierarchy rules stay
unchanged.

## Tags (`fin004_tag` / `fin005_tag_link`)

- **Free labels** owned by the user: `name` (unique per user), `color`.
- **Polymorphic link** (`TagLink`): a tag can attach to any of these `entity_type`s:
  `account`, `card`, `card-statement`, `transaction`, `recurring-transaction`, `pending-transaction`.
- No physical FK on `entity_id` (polymorphic) — the application validates that the target entity
  exists and belongs to the user. A trio `(tag_id, entity_type, entity_id)` is unique (no duplicate
  links).
- Deleting a tag **cascades** its links (`ON DELETE CASCADE`), audited.
- Filterable in listings (e.g. `GET /transactions?tags=`).

### Tags screen

The compact list follows the shared screen patterns: a heading, New tag action, accent-insensitive
name search, named row menus and a count footer. Clicking a row opens editing. Names keep theme
text colors; a bordered swatch carries the selected color so even white or yellow tags stay readable.
Delete asks for confirmation with the tag name and warns that its links will be removed.

The form keeps name and optional color visible, offers Choose color and Clear color, and previews
the name and swatch as they change. Clearing a color sends `null`. Desktop uses an internally
scrolling panel with a sticky header; phones use page scrolling without horizontal overflow.
Empty lists and searches have distinct messages. API contracts remain unchanged.

### Applying tags

The account, card and statement pages and the transaction drawer have a tag picker that saves as
soon as the selection changes (`EntityTags`). The accounts and cards lists, and "More filters" on the
transactions list, filter by tag (any of the chosen tags).

### API

| Method | Route | Purpose |
|---|---|---|
| GET / POST / PUT / DELETE | `/tags`, `/tags/{id}` | CRUD |
| GET | `/tags/{id}/links` | Links of a tag |
| GET | `/tags/entities/{entityType}/{entityId}` | Tag ids on one entity |
| POST | `/tags/{id}/links` | Add a link |
| DELETE | `/tags/{id}/links/{entityType}/{entityId}` | Remove a link |
| PUT | `/{entity}/{id}/tags` | Replace the whole tag set of an account/card/statement/transaction |

Audit: `tag.created/updated/deleted/linked/unlinked`.
