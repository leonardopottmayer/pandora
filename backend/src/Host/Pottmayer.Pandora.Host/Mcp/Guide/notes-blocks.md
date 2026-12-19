# Notes: page content

## The document

`notes_create_page` takes either `text` (plain text, one block per line; `#`, `-`, `[ ]`, `>` line starts
become headings, lists, to-dos and quotes) or `content`, a block document:

```json
{ "version": 1, "blocks": [
  { "id": "a1b2c3d4e5f6", "type": "heading", "props": { "level": 1 }, "content": [{ "text": "Title" }] },
  { "id": "b2c3d4e5f6a1", "type": "paragraph", "content": [{ "text": "Hello " }, { "text": "world", "marks": [{ "type": "bold" }] }] }
] }
```

- A block: `id` (unique in the page; 12 lowercase hex characters is what the editor makes), `type`,
  optional `props`, `content` (inlines) and `children` (blocks).
- The server checks the shape (valid JSON, ids unique, at most 2 MB, 10,000 blocks, 24 levels) and the
  props of every type in the catalog below: a prop the type does not take, or a wrong value, is a
  `Pages.InvalidContent` error that names the block and the prop. A null prop counts as absent. A type
  not in the catalog is saved as sent.
- **Updating:** `notes_update_page` replaces every block. Read with `notes_get_page`, keep the ids
  (comments and synced copies point at them), send everything back.
- **Tags:** a `tags` block, first in the page: `{ "type": "tags", "props": { "tags": ["dotnet"] } }`
  (names; new ones are created).

## Inlines (`content`)

| Inline | JSON |
|---|---|
| Text | `{ "text": "...", "marks": [...] }`; marks: `bold`, `italic`, `underline`, `strike`, `code`, `{ "type": "link", "attrs": { "href": "https://..." } }`, `{ "type": "color", "attrs": { "color": "red" } }`, `{ "type": "highlight", "attrs": { "color": "yellow" } }` |
| Page mention | `{ "mention": { "page": "<page id>" } }` |
| Date | `{ "date": { "value": "2026-12-25" } }` or `"2026-12-25T14:00"` (local time) |
| Status pill | `{ "status": { "label": "Done", "color": "green" } }` |
| Another module's item | `{ "item": { "module": "agenda", "kind": "task", "id": "<id>", "label": "Buy milk" } }`; kinds: agenda `task`, `reminder`; finances `account`, `card` |
| Formula | `{ "math": { "latex": "x^2" } }` |

Colors (text, background, status, highlight): `gray`, `orange`, `yellow`, `green`, `blue`, `purple`,
`magenta`, `red`. A line break inside a block is `\n` in the text.

## Blocks

Text blocks (`paragraph`, `heading`, list items, `quote`, `code`, `callout`, `toggle`) also take
`props.color`, `props.background` and `props.align` (`center`, `right`).

| Type | Props and body |
|---|---|
| `paragraph` | `content` |
| `heading` | `level` 1–3. Collapsible: `toggle: true`, `open`, the section in `children` (the title is plain text) |
| `bulleted`, `numbered` | `content`; nested items in `children` |
| `todo` | `checked`; `content` |
| `toggle` | `open`; the title in `content` (**plain text, marks are dropped**); the body in `children` |
| `quote` | `content` |
| `divider` | none |
| `callout` | `tone`: `note`, `info`, `success`, `warning`, `error`; `title` (plain string); the body in `children` |
| `columns` | `children`: 2 to 4 blocks of type `column`, each with its blocks in `children` |
| `code` | `language` (`csharp`, `json`, `ts`, `sql`...); the code as one text inline in `content` |
| `table` | `header: true` for a header row; `rows`: rows of cells, each cell a list of inlines: `[[[{"text":"A"}],[{"text":"B"}]]]` |
| `mermaid` | `code`: the Mermaid source (`\n` between lines). Keep message texts short; wide diagrams shrink to the page width |
| `math` | `latex` (KaTeX) |
| `synced` | the shared blocks in `children` |
| `synced-ref` | `pageId`, `blockId`: a live copy of a `synced` block (the id of the `synced` block itself) |
| `template-button` | `label`; the template blocks in `children` (inserted as a copy on click) |
| `decision` | `status`: `decided`, `rejected`, or absent for open; the text in `content` |
| `breadcrumb`, `subpages` | none: the page's path; its child pages |
| `tag-pages` | `tags`: names; lists the pages carrying them |
| `properties` | `rows`: `[{ "key": [inlines], "value": [inlines] }]` |
| `ai` | `prompt` (string), `output` (a list of inlines), `generatedAt` (ISO instant) |
| `page-link` | `pageId`; `look: "preview"` shows the first lines, absent shows a card |
| `bookmark` | `url`, and what the card shows: `title`, `description`, `siteName`, `imageUrl`, `iconUrl` (set them yourself; the card never fetches them) |
| `embed` | `url`: YouTube, Vimeo, Loom, Figma, Maps, Drive/Docs, Miro, CodePen, gists, oEmbed sites; others show a card |
| `video` | `url` (YouTube, Vimeo, Loom or a video file) |
| `agenda-list` | `{ "mode": "today" }`, `{ "mode": "tasks", "listId": "<id>" }` or `{ "mode": "events", "days": 7 }` (7 or 30, `calendarId` optional) |
| `finance-summary` | `{ "mode": "account", "accountId": "<id>" }`, `{ "mode": "card", "cardId": "<id>" }` or `{ "mode": "expenses", "month": "2026-12" }` |

`agenda-list` and `finance-summary` keep only this configuration; the numbers are read live when the page
opens.

## Media

`image` (`mediaId` or `src`: an image URL; `width`, `align`; caption in `content`), `gallery`
(`items: [{ "mediaId": "...", "caption": "..." }]`), `file` (`mediaId`, `name`), `audio` and `pdf`
(`mediaId` + `name`, or `url`). A `mediaId` is the id of a file already in the library (`files_list_library_files`). To add a
new file, `files_create_upload_link` gives a one-time URL to `POST` it to (`curl -F "file=@photo.png" <url>`),
and the answer's `id` is the `mediaId`; without a shell, use `src`/`url` with a public address, or ask the
user to drop the file in the editor.

The library's folders are the Files module's, not Notes': `files_list_library_folders`,
`files_create_library_folder` (`parentId` null for the top), `files_rename_library_folder`,
`files_move_library_folder`, `files_delete_library_folder` (what it holds moves up a level). Put a file in a
folder with `files_update_library_file` (`folderId`, or `toRoot`), or upload straight into one with
`files_create_upload_link` (`folderId`).

## Around the content

`notes_add_comment` (on a block id), `notes_favorite_page`, `notes_set_page_verification`,
`notes_set_page_locked`, `notes_set_tag_color` (a CSS color such as `#7c3aed`), `notes_move_page`.
Put a page under another with `parentId` on create.
