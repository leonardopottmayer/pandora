-- 20261227120000-copy-notes-media-to-library.up.sql

-- Step L2 of the library (docs/projects/2026-12-15-library): the Notes media library moves into Files.
-- Ids are kept (D6), so page contents, notes.nte010_page_media and the /notes/media/{id} URLs keep
-- pointing at the same file. An item deleted from the Notes library comes along only while a page
-- still shows it; the others are gone for the user already. notes.nte002/nte003/nte008/nte009 stay for
-- one release, so the previous image still runs on a rollback, and are dropped by a later migration.

-- Each user with Notes media or folders gets the Notes module folder (D5).
INSERT INTO files.fil007_library_folder (user_id, parent_id, name, module)
SELECT owners.user_id, NULL, 'Notes', 'notes'
FROM (
	SELECT user_id FROM notes.nte002_media
	UNION
	SELECT user_id FROM notes.nte008_media_folder
) owners
WHERE NOT EXISTS (
	SELECT 1 FROM files.fil007_library_folder f WHERE f.user_id = owners.user_id AND f.module = 'notes'
);

-- The Notes folders, inside it; a folder at the top of the Notes library goes under the module folder.
INSERT INTO files.fil007_library_folder (id, user_id, parent_id, name, module, created_by, created_at, updated_by, updated_at)
SELECT f.id, f.user_id, COALESCE(f.parent_id, m.id), f.name, NULL, f.created_by, f.created_at, f.updated_by, f.updated_at
FROM notes.nte008_media_folder f
JOIN files.fil007_library_folder m ON m.user_id = f.user_id AND m.module = 'notes';

CREATE TEMPORARY TABLE copied_media ON COMMIT DROP AS
SELECT n.*, lower(substring(n.original_file_name FROM '\.([^.]+)$')) AS ext
FROM notes.nte002_media n
WHERE n.deleted_at IS NULL
	OR EXISTS (SELECT 1 FROM notes.nte010_page_media pm WHERE pm.media_id = n.id);

-- The bytes, the item's and its thumbnail's, under the same ids (the storage keys).
INSERT INTO files.fil012_file_blob (id, file_name, content_type, size_bytes, content, created_at)
SELECT b.id, b.file_name, b.content_type, b.size_bytes, b.content, b.created_at
FROM notes.nte003_file_blob b
WHERE b.id::text IN (
	SELECT storage_key FROM copied_media
	UNION
	SELECT r.storage_key FROM notes.nte009_media_rendition r JOIN copied_media c ON c.id = r.media_id
);

-- The files. Extension, category and fingerprint are worked out the way the library does on upload
-- (LibraryFile.ExtensionOf, FileCategory.FromExtension, Files.Agent's Fingerprint: SHA-256 of the
-- whole content up to 128 KiB, else of its first and last 64 KiB).
INSERT INTO files.fil008_library_file (
	id, user_id, folder_id, name, original_file_name, extension, content_type, category, size_bytes,
	fingerprint, width, height, storage_backend, storage_key, created_by, created_at, updated_by, updated_at)
SELECT
	c.id, c.user_id, COALESCE(c.folder_id, m.id), c.name, c.original_file_name,
	CASE WHEN length(c.ext) <= 50 THEN c.ext END,
	c.content_type,
	CASE
		WHEN c.ext = ANY ('{mkv,mp4,avi,mov,wmv,flv,webm,m4v,mpg,mpeg,ts,m2ts,vob,3gp}') THEN 'video'
		WHEN c.ext = ANY ('{mp3,flac,wav,aac,ogg,m4a,wma,opus,aiff,alac}') THEN 'audio'
		WHEN c.ext = ANY ('{jpg,jpeg,png,gif,bmp,tif,tiff,webp,heic,heif,raw,cr2,cr3,nef,arw,dng,svg,psd}') THEN 'image'
		WHEN c.ext = ANY ('{pdf,doc,docx,odt,rtf,txt,md,xls,xlsx,ods,csv,ppt,pptx,odp}') THEN 'document'
		WHEN c.ext = ANY ('{epub,mobi,azw,azw3,djvu,cbz,cbr,fb2}') THEN 'ebook'
		WHEN c.ext = ANY ('{zip,rar,7z,tar,gz,bz2,xz,tgz,iso}') THEN 'archive'
		WHEN c.ext = ANY ('{cs,js,tsx,jsx,py,java,c,cpp,h,go,rs,rb,php,html,css,scss,json,xml,yml,yaml,sql,sh,ps1,kt,swift}') THEN 'code'
		ELSE 'other'
	END,
	c.size_bytes,
	CASE
		WHEN length(b.content) <= 131072 THEN encode(sha256(b.content), 'hex')
		ELSE encode(sha256(substring(b.content FROM 1 FOR 65536) || substring(b.content FROM length(b.content) - 65535)), 'hex')
	END,
	c.width, c.height, c.storage_backend, c.storage_key, c.created_by, c.created_at, c.updated_by, c.updated_at
FROM copied_media c
JOIN files.fil007_library_folder m ON m.user_id = c.user_id AND m.module = 'notes'
JOIN notes.nte003_file_blob b ON b.id::text = c.storage_key;

INSERT INTO files.fil009_library_rendition (id, file_id, purpose, width, height, content_type, size_bytes, storage_backend, storage_key, created_at)
SELECT r.id, r.media_id, r.purpose, r.width, r.height, r.content_type, r.size_bytes, r.storage_backend, r.storage_key, r.created_at
FROM notes.nte009_media_rendition r
JOIN files.fil008_library_file f ON f.id = r.media_id;
