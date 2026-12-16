-- 20261226120000-create-table-fil007-library-folder.up.sql

-- A folder of the library: a name in a tree, nothing on disk (unrelated to the catalog's folders, which
-- mirror a disk). module marks the folder a module's uploads land in (finances, notes, projects,
-- whiteboards), created on first use; once created it is an ordinary folder the user can rename or move.
CREATE TABLE files.fil007_library_folder (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	parent_id uuid NULL,
	name VARCHAR(100) NOT NULL,
	module VARCHAR(20) NULL,
	created_by UUID NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_by UUID NULL,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE files.fil007_library_folder
ADD CONSTRAINT pk_fil007 PRIMARY KEY (id);

ALTER TABLE files.fil007_library_folder
ADD CONSTRAINT fk_fil007_parent_id FOREIGN KEY (parent_id)
REFERENCES files.fil007_library_folder (id);

ALTER TABLE files.fil007_library_folder
ADD CONSTRAINT chk_fil007_module
CHECK (module IS NULL OR module IN ('finances', 'notes', 'projects', 'whiteboards'));

CREATE INDEX ix_fil007_user_id ON files.fil007_library_folder (user_id);

-- One module folder per module and user.
CREATE UNIQUE INDEX uq_fil007_user_module ON files.fil007_library_folder (user_id, module)
WHERE module IS NOT NULL;
