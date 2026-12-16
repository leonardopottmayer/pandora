# Media Library

[← Back to index](../README.md) · Related: [Data Model](data-model.md), [Blocks & Editor](blocks.md), [API Reference](api-reference.md)

---

## 1. What it is

The images and files notes show are **files of the shared library** in Files
([Files §9](../../files/en/product-plan.md#9-library)). Notes keeps only their ids, in the blocks; the
bytes, the name, the folder, tags and thumbnails live in the library. Since 2026-12 (library project
L2) Notes has no library of its own and no `/notes/library` screen: that route sends to
`/files/library`.

Pasting or dropping a file in the editor, or "Upload and insert" in the picker, sends it through
`POST /notes/media`, which adds it to the library's **Notes** folder (`ILibrary.AddAsync` with module
`notes`) and inserts the block that shows it.

## 2. What Notes still serves

The URLs a note embeds stay the same, so existing content keeps working:

- `GET /notes/media/{id}` and `GET /notes/media/{id}/thumbnail` open the library file
  (`ILibrary.OpenAsync`) for its owner, with **`Cache-Control: private, max-age=31536000, immutable`** —
  an id points at bytes that never change.
- `GET /notes/media/lookup?ids=` answers many ids at once (up to 200) as `MediaItemDto`
  (`kind` = `image` when the library measured it, else `file`); ids that are not the user's are left
  out. A file card takes its size from here.
- A public page fetches the bytes through `/public/notes/pages/{token}/media/{id}`, which serves only
  the files that page uses, from the page owner's library.

The token lives in `localStorage`, not in a cookie, so neither an `<img src>` nor a click reaches these
routes alone: the client fetches the blob through the `apiClient` (`lib/api/blob.ts`) and uses an
object URL (`hooks/useMediaUrls.ts`).

Thumbnails (WebP up to 400 px, for images above that), upload limits and refused files are the
library's rules; see Files §9.

## 3. Media inside notes

**Inserting.** `/image` and `/file` in the slash menu, or the image button on the page toolbar, open
the library picker (`components/library/MediaPickerModal.tsx` over the shared
`src/components/library/LibraryFilePicker.tsx`): folders, search, grid, and "Upload and insert".
`/gallery`, `/audio` and `/pdf` take library files too. Every one of these blocks stores the file's
`mediaId`; see [Blocks & Editor §3](blocks.md#media).

- An **image block** has a width, an alignment (`left`, `center`, `right`; a floated image drops its
  float on a phone) and a caption. A click opens it full screen.
- A **file block** draws as a card with icon, name and size; a click downloads it.
- A **cover** and a **page icon** (`media:{id}`) can be library images too.

## 4. Which notes use each file

`nte010_page_media` is derived from the document on every save, like the page links
(`PageMediaSynchronizer`): every `mediaId` in any block's props, plus a library cover or icon, of a
file the user owns, becomes a row. Removing the block takes the row away; deleting the page for good
takes all of its rows.

Notes registers `NotesLibraryUsageSource` (`ILibraryUsageSource`), so the library lists those pages as
the file's usages (linking to `/notes/{pageId}`), counts it out of **Unused**, and **refuses to delete
it** while a page shows it (409 `Files.LibraryFileInUse`).

## 5. The old tables

`nte002_media`, `nte003_file_blob`, `nte008_media_folder` and `nte009_media_rendition` were copied into
the library with the same ids (migration `20261227120000-copy-notes-media-to-library`): the folders
under the Notes module folder, the live items plus deleted ones a page still showed. Nothing reads them
anymore; they stay one release for a rollback and are dropped by a later migration.
