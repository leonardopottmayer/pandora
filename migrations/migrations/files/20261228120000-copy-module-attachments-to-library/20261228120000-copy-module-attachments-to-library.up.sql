-- 20261228120000-copy-module-attachments-to-library.up.sql

-- Step L3 of the library (docs/projects/2026-12-15-library): the attachments of Finances and Projects
-- and the board images of Whiteboards move into Files. Each file keeps the id of the module row that
-- held it (D6), so that row's new library_file_id is its own id. The module tables and their blob
-- tables stay for one release, so the previous image still runs on a rollback, and are dropped by a
-- later migration.

CREATE TEMPORARY TABLE incoming ON COMMIT DROP AS
SELECT a.id, a.user_id, 'finances'::text AS module, 'Finances'::text AS folder_name,
	a.file_name AS name, a.content_type, a.size_bytes, NULL::int AS width, NULL::int AS height,
	b.id AS blob_id, b.file_name AS blob_name, b.content, b.created_at AS blob_created_at,
	NULL::uuid AS preview_id, a.created_at
FROM finances.fin017_attachment a
JOIN finances.fin018_file_blob b ON b.id::text = a.storage_key
UNION ALL
SELECT a.id, a.uploaded_by, 'projects', 'Projects',
	a.file_name, a.content_type, a.size_bytes, NULL, NULL,
	b.id, b.file_name, b.content, b.created_at,
	NULL, a.created_at
FROM projects.prj023_attachment a
JOIN projects.prj024_file_blob b ON b.id::text = a.storage_key
UNION ALL
SELECT i.id, i.user_id, 'whiteboards', 'Whiteboards',
	i.name, i.content_type, i.size_bytes, i.width, i.height,
	b.id, b.file_name, b.content, b.created_at,
	p.id, i.created_at
FROM whiteboards.wbd005_image i
JOIN whiteboards.wbd006_file_blob b ON b.id::text = i.storage_key
LEFT JOIN whiteboards.wbd006_file_blob p ON p.id::text = i.preview_storage_key;

ALTER TABLE incoming ADD COLUMN ext text;
UPDATE incoming SET ext = lower(substring(name FROM '\.([^.]+)$'));

-- Each user's module folder (D5), when they have something to put in it.
INSERT INTO files.fil007_library_folder (user_id, parent_id, name, module)
SELECT DISTINCT i.user_id, NULL::uuid, i.folder_name, i.module
FROM incoming i
WHERE NOT EXISTS (
	SELECT 1 FROM files.fil007_library_folder f WHERE f.user_id = i.user_id AND f.module = i.module
);

-- The bytes under the same ids (the storage keys); a board image's preview too.
INSERT INTO files.fil012_file_blob (id, file_name, content_type, size_bytes, content, created_at)
SELECT blob_id, blob_name, content_type, size_bytes, content, blob_created_at FROM incoming;

INSERT INTO files.fil012_file_blob (id, file_name, content_type, size_bytes, content, created_at)
SELECT p.id, p.file_name, p.content_type, p.size_bytes, p.content, p.created_at
FROM incoming i
JOIN whiteboards.wbd006_file_blob p ON p.id = i.preview_id;

-- The files. Extension, category and fingerprint are worked out the way the library does on upload
-- (see 20261227120000-copy-notes-media-to-library). Finances and Projects never measured their
-- images, so those come without dimensions or thumbnail.
INSERT INTO files.fil008_library_file (
	id, user_id, folder_id, name, original_file_name, extension, content_type, category, size_bytes,
	fingerprint, width, height, storage_backend, storage_key, created_by, created_at)
SELECT
	i.id, i.user_id, m.id, i.name, i.name,
	CASE WHEN length(i.ext) <= 50 THEN i.ext END,
	i.content_type,
	CASE
		WHEN i.ext = ANY ('{mkv,mp4,avi,mov,wmv,flv,webm,m4v,mpg,mpeg,ts,m2ts,vob,3gp}') THEN 'video'
		WHEN i.ext = ANY ('{mp3,flac,wav,aac,ogg,m4a,wma,opus,aiff,alac}') THEN 'audio'
		WHEN i.ext = ANY ('{jpg,jpeg,png,gif,bmp,tif,tiff,webp,heic,heif,raw,cr2,cr3,nef,arw,dng,svg,psd}') THEN 'image'
		WHEN i.ext = ANY ('{pdf,doc,docx,odt,rtf,txt,md,xls,xlsx,ods,csv,ppt,pptx,odp}') THEN 'document'
		WHEN i.ext = ANY ('{epub,mobi,azw,azw3,djvu,cbz,cbr,fb2}') THEN 'ebook'
		WHEN i.ext = ANY ('{zip,rar,7z,tar,gz,bz2,xz,tgz,iso}') THEN 'archive'
		WHEN i.ext = ANY ('{cs,js,tsx,jsx,py,java,c,cpp,h,go,rs,rb,php,html,css,scss,json,xml,yml,yaml,sql,sh,ps1,kt,swift}') THEN 'code'
		ELSE 'other'
	END,
	i.size_bytes,
	CASE
		WHEN length(i.content) <= 131072 THEN encode(sha256(i.content), 'hex')
		ELSE encode(sha256(substring(i.content FROM 1 FOR 65536) || substring(i.content FROM length(i.content) - 65535)), 'hex')
	END,
	i.width, i.height, 'Database', i.blob_id::text, i.user_id, i.created_at
FROM incoming i
JOIN files.fil007_library_folder m ON m.user_id = i.user_id AND m.module = i.module;

-- A board image's preview (WebP, 1024 px on the longer side) becomes the file's thumbnail.
INSERT INTO files.fil009_library_rendition (file_id, purpose, width, height, content_type, size_bytes, storage_backend, storage_key, created_at)
SELECT i.id, 'thumbnail',
	round(i.width * 1024.0 / greatest(i.width, i.height))::int,
	round(i.height * 1024.0 / greatest(i.width, i.height))::int,
	p.content_type, p.size_bytes, 'Database', p.id::text, p.created_at
FROM incoming i
JOIN whiteboards.wbd006_file_blob p ON p.id = i.preview_id;
