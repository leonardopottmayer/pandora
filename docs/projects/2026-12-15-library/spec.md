# Library: spec

[Summary](README.md)

> Designed on 2026-12-15. Steps L1–L4 (§9). Decisions D1–D8 (§2) chosen by the user on 2026-12-15.
>
> Related: [Files](../../modules/files/README.md) ([product plan](../../modules/files/en/product-plan.md)) ·
> [Notes media](../../modules/notes/README.md) · [Finances](../../modules/finances/README.md) ·
> [Projects](../../modules/projects/README.md) · [Whiteboards](../../modules/whiteboards/README.md) ·
> [Desktop client](../../architecture/en/desktop-client.md)

---

## 1. What it does

Today four modules keep files, each in its own way and its own table:

| Module | What | Rows | Bytes table | Prod (2026-12-15) |
|---|---|---|---|---|
| Notes | Media library: folders, names, thumbnails, "where it is used" | `nte002_media`, `nte008_media_folder`, `nte009_media_rendition`, `nte010_page_media` | `nte003_file_blob` | 91 files, 12 MB |
| Finances | Attachments of transactions, pending transactions and card statements (bill, receipt, invoice), or unassigned | `fin017_attachment` | `fin018_file_blob` | 8 files, 624 kB |
| Projects | Attachments of an item | `prj023_attachment` | `prj024_file_blob` | 0 |
| Whiteboards | Images on a board, and the board's picture | `wbd005_image` | `wbd006_file_blob` | 0 |

Each one repeats upload, download, size limits and cleanup, and a file uploaded in one module can't be
seen or reused in another.

After this work there is **one library**, in the Files module, next to the catalog:

- **Files** becomes "my files", with two areas:
  - the **Catalog** (what exists today): what is on the user's disks; Pandora only knows it exists;
  - the **Library** (new): files Pandora keeps. Folders, rename, move, tags, search, preview, download,
    and "where is this used".
- **Modules keep only a reference** (the library file's id). Attaching a receipt to a transaction still
  happens on the transaction screen, but the file lands in the library; the transaction keeps the id
  and what belongs to it (the kind and note of a Finances attachment, the page that uses a Notes image).
- When attaching, the user can **send a new file or pick one already in the library**.
- Later, the **Pandora Desktop** can keep a copy of chosen library folders on a disk (the homelab's
  large drive), as a backup the user controls.

### What it is not

- **Not shared between users.** Each user has their own library, like every other module.
- **Not a sync tool.** The disk copy (L4) goes one way, Pandora → disk.
- **Not every file Pandora handles.** Bank statement imports (`fin013_import_file`) are input to be
  processed, e-mail attachments live in the mailbox, the Assistant's file queue is transient: they stay
  where they are.

### Both directions, later

The library and the catalog meet in two ways. Only the first is planned (L4); the second is written
down so nothing here closes it off:

- **Library → disk** (L4): the agent writes a copy of library files into a folder on a device. That
  folder can be a catalog root, so the copy also shows up in the catalog; the fingerprint (Files §4.1)
  tells it is the same file.
- **Disk → library** (an idea, no step): "add to the library" on a catalog entry. The bytes are on the
  device, so the agent uploads them when it is online, and the new library file remembers the entry it
  came from. Then any module can use it like any other library file.

---

## 2. Decisions

| # | Question | Options | Chosen |
|---|---|---|---|
| D1 | Where the library lives | **A** inside Files, next to the catalog · B a new module | **A** |
| D2 | Is the library behind Files' opt-in switch? | **A** no: the library is always on; the switch keeps gating only the catalog and the agent · B yes | **A**: Finances and Notes attachments can't depend on a switch that starts off |
| D3 | Removing an attachment in a module | **A** only unlinks: the file stays in the library · B also deletes the file when nothing else uses it | **A**: nothing disappears behind the user's back; the library has an "unused" filter to clean up |
| D4 | Deleting a library file that is in use | **A** goes to the trash (30 days), the modules show "file in the trash" with a restore link · B blocked while in use: the dialog lists where it is used · C deleted, the modules lose the link | **B**: the simplest rule that never breaks a reference; the trash can come later |
| D5 | Where a file sent from a module lands | **A** an automatic folder per module (`Finances`, `Notes`, `Projects`, `Whiteboards`), created on first use, which the user can rename or move · B the library's root | **A** |
| D6 | Ids of the files that move in (Notes media, etc.) | **A** keep the same ids: references, page contents and `/notes/media/{id}` URLs keep working · B new ids and rewrite the references | **A** |
| D7 | Moving the existing files | **A** SQL migrations copy rows and bytes into `files` (same database, ids kept), one module per step · B an application job | **A**: migris already runs before each release; the copy is checked by counting rows |
| D8 | Tags | **A** library tags now, in a table the catalog's tags (F3) reuse later · B wait for F3 | **A** |

---

## 3. Vocabulary

| Term | Meaning |
|---|---|
| **Library file** | A file Pandora keeps: name, extension, content type, size, fingerprint, optional width/height, folder, tags. Its bytes are in the storage (§6). |
| **Library folder** | A folder of the library, nested. Unrelated to the catalog's folders, which mirror a disk. |
| **Usage** | A place that references a library file: "Transaction *Mercado 12/12* (receipt)", "Page *Viagem*", "Item PAN-42". Each module reports its own usages (§5.2). |
| **Module folder** | The folder a module's uploads land in (D5). An ordinary folder once created. |
| **Rendition** | A smaller derived image (today only the thumbnail), made by the library for images. |

---

## 4. Data

Enum values use hyphens, columns snake_case. No FK leaves the `files` schema. New tables continue the
module's numbering (`fil001`–`fil006` exist; the catalog's tags were planned as `fil007`+ and are now
the shared tags).

**`fil007_library_folder`**: `id`, `user_id`, `parent_id` → fil007 (null = root), `name` (100),
`module` (null, or `finances` | `notes` | `projects` | `whiteboards` for a module folder, D5),
`created_at/by`, `updated_at/by`. Unique `(user_id, parent_id, lower(name))`; unique `(user_id, module)`
where `module` is not null.

**`fil008_library_file`**: `id`, `user_id`, `folder_id` → fil007 (null = root), `name` (255, what the
user sees and renames), `original_file_name` (255), `extension`, `content_type`, `category` (the
catalog's categories: image, video, audio, document, ...), `size_bytes`, `fingerprint` (Files §4.1, so
the disk copy and the catalog recognize it), `width`, `height` (images, null otherwise),
`storage_backend`, `storage_key`, `created_at/by`, `updated_at/by`. Index `(user_id, folder_id)`; index
`(user_id, fingerprint)`; trigram index on `name`.

**`fil009_library_rendition`**: `id`, `file_id` → fil008 (cascade), `purpose` (`thumbnail`), `width`,
`height`, `content_type`, `size_bytes`, `storage_backend`, `storage_key`, `created_at`. Unique
`(file_id, purpose)`. The same as `nte009` today.

**`fil010_tag`**: `id`, `user_id`, `name` (50), `color` (null), `created_at`. Unique
`(user_id, lower(name))`.

**`fil011_library_file_tag`**: `file_id` → fil008 (cascade), `tag_id` → fil010 (cascade). PK
`(file_id, tag_id)`. The catalog's entry tags (F3) get their own link table against `fil010`.

**`fil012_file_blob`**: the bytes (§6), mapped by `FileBlobMapping` like every module's blob table.

The modules then hold only ids:

| Module | Today | After |
|---|---|---|
| Notes | `nte002`/`nte003`/`nte008`/`nte009` | dropped after the copy (L2); `nte010_page_media.media_id` now points at a library file (same id, D6) |
| Finances | `fin017` with name/type/size/storage, `fin018` | `fin017` keeps `id`, owner columns, `kind`, `note`, gains `library_file_id`; the file columns and `fin018` go (L3) |
| Projects | `prj023` with name/type/size/storage, `prj024` | `prj023` keeps `id`, `item_id`, `uploaded_by`, gains `library_file_id`; the rest goes (L3) |
| Whiteboards | `wbd005` with storage and preview, `wbd006` | `wbd005` keeps `id`, `board_id`, gains `library_file_id`; the preview is the library's thumbnail (L3) |

Dropping a column or table is a new migration after the copy, never an edit (prod rule).

---

## 5. Backend

### 5.1 The port modules call

In `Files.Abstractions`, so modules depend only on it (coding standards: ports in Abstractions):

```csharp
public interface ILibrary
{
    // Upload from a module screen: lands in the module folder (D5), returns the file.
    Task<LibraryFileInfo> AddAsync(Guid userId, string module, string fileName, string contentType, byte[] content, CancellationToken ct = default);
    // Pick an existing file: checks it exists and belongs to the user.
    Task<LibraryFileInfo?> GetAsync(Guid userId, Guid fileId, CancellationToken ct = default);
    Task<IReadOnlyList<LibraryFileInfo>> GetManyAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);
    // Bytes, for a module endpoint that keeps serving its old URL (D6).
    Task<StoredFile?> OpenAsync(Guid userId, Guid fileId, LibraryRendition rendition = LibraryRendition.Original, CancellationToken ct = default);
}
```

`LibraryFileInfo`: id, name, content type, size, category, width, height, thumbnail available.
There is no delete in the port: removing an attachment only unlinks (D3), and deleting a file is the
user's act in the library (D4).

### 5.2 Usages

Like `IExternalAccountUsageSource` in Integrations: each module that references library files implements
`ILibraryUsageSource` (in `Files.Abstractions`), and Files collects every registration through DI
without referencing any module.

```csharp
public interface ILibraryUsageSource
{
    Task<IReadOnlyList<LibraryUsage>> ListAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);
}
// LibraryUsage(FileId, Module, Label, Url): "Transaction Mercado 12/12 (receipt)", "/finances/transactions/…".
```

Used for "where is this used" on a file, the "unused" filter (asked per page of files), and the
delete check (D4 B).

### 5.3 API (`/api/v1/files/library`)

| Method | Route | Does |
|---|---|---|
| GET | `/folders` | The folder tree (names and counts only). |
| POST, PUT, DELETE | `/folders`, `/folders/{id}` | Create, rename/move, delete (empty only). |
| GET | `/` | Files of a folder, or search (`q`, `tagIds`, `category`, `unused`), paged. |
| POST | `/` | Upload into a folder (multipart; 25 MB, the limit Notes and Finances use today). |
| GET | `/{id}` | The file, with its tags and usages. |
| PUT | `/{id}` | Rename, move, set tags. |
| DELETE | `/{id}` | Delete; 409 `Files.LibraryFileInUse` with the usages when in use (D4 B). |
| GET | `/{id}/content`, `/{id}/thumbnail` | Bytes (download, or inline for preview). |
| GET, POST, PUT, DELETE | `/tags`, `/tags/{id}` | Tags. |

Module endpoints that serve files today (`/notes/media/{id}`, the Finances and Projects attachment
contents, the board images) keep their routes and answer through `ILibrary.OpenAsync`.

### 5.4 Assistant and MCP

`files_*` library tools (list, search, get, rename, move, tag, delete) replace the Notes media tools
(`notes_list_media`, `notes_move_media`, ...), which go away in L2. The `pandora_guide` topics change
with them.

---

## 6. Storage

The bytes stay in Postgres, through the existing `IFileStorage` (`AddPandoraDatabaseFileStorage`), in
`fil012_file_blob`. The library rows record `storage_backend`, so moving to an object store later (a
bucket on the homelab with Garage, or R2) is another `IFileStorage` and a copy job, with no change to
the modules. That move is not a step here: it waits until the volume asks for it (videos, larger files).

---

## 7. Frontend

- **Files menu**: *Library* first (it is what everyone uses), *Catalog* after it (it needs the agent).
- **Library page**, copying the [Catalog page](../../../client-web/src/modules/files/pages/CatalogPage.tsx)
  layout: folder tree on the left, files on the right as a grid of thumbnails or a table, search, tag
  and category filters, "unused" filter. A file opens a side panel: preview, rename, folder, tags,
  "where is it used" with links, download, delete.
- **A shared picker** (`LibraryFilePicker`): "Upload a file" or "Pick from the library", used by the
  attachment dialogs of Finances and Projects, the Notes image/file blocks and the board's image tool.
- The Notes media screen and dialog become the library picker; the Notes media page goes away (L2).

---

## 8. Tests

- Integration (Files): upload into a module folder (created once), rename/move/tags, search, the
  "in use" refusal with usages from a fake `ILibraryUsageSource`, thumbnail of an image, another user's
  file is 404.
- Each migration step: a test that seeds the old tables, runs the migration, and checks rows, bytes and
  ids (D6, D7). The existing module tests keep passing against the new storage.
- Web: the picker (upload and pick), the library page (folder navigation, delete refusal).

---

## 9. Steps

| Step | What | Done when |
|---|---|---|
| L1 | Library in Files: `fil007`–`fil012`, `ILibrary`, `ILibraryUsageSource`, API, tags, thumbnails, the Library page, `files_*` tools | Files can be uploaded, organized, tagged, searched and downloaded in the library page; nothing uses it yet |
| L2 | Notes moves in: migration copies `nte002/003/008/009` (ids kept), Notes uses `ILibrary` and reports usages, the media page and tools go | Every existing Notes page shows its images; the 91 files are in the library under `Notes`, in their old folders |
| L3 | Finances, Projects and Whiteboards move in, with the picker | Attaching a receipt from the transaction screen puts it in `Finances`; picking an existing library file works in the three modules |
| L4 | Desktop copy: choose library folders and a folder on a device; the agent writes new and changed files there, never deletes | A library folder chosen for the homelab drive has its files there after the next run, and the folder's catalog root shows them |

L4 changes a Files principle on purpose: today *"the agent is read-only"*. After L4 it writes, but only
inside the copy folders the user chose, and only library files. The catalog's scan stays read-only.
