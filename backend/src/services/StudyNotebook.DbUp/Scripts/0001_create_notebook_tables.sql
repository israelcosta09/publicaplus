CREATE TABLE IF NOT EXISTS notebook_pages (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    concept_title VARCHAR(200) NOT NULL,
    scene_json JSONB NOT NULL DEFAULT '{}'::jsonb,
    latex_blocks_json JSONB NOT NULL DEFAULT '[]'::jsonb,
    video_url VARCHAR(500) NULL,
    video_timestamp_seconds INTEGER NOT NULL DEFAULT 0,
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_notebook_pages PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_notebook_pages_student_id
    ON notebook_pages (student_id);

CREATE INDEX IF NOT EXISTS ix_notebook_pages_course_code
    ON notebook_pages (course_code);

CREATE TABLE IF NOT EXISTS video_bookmarks (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    notebook_page_id UUID NULL,
    course_code VARCHAR(40) NOT NULL,
    video_url VARCHAR(500) NOT NULL,
    title VARCHAR(200) NOT NULL,
    timestamp_seconds INTEGER NOT NULL DEFAULT 0,
    concept_note VARCHAR(1000) NOT NULL DEFAULT '',
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_video_bookmarks PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_video_bookmarks_student_id
    ON video_bookmarks (student_id);

CREATE INDEX IF NOT EXISTS ix_video_bookmarks_notebook_page_id
    ON video_bookmarks (notebook_page_id);

CREATE INDEX IF NOT EXISTS ix_video_bookmarks_course_code
    ON video_bookmarks (course_code);

ALTER TABLE notebook_pages ENABLE ROW LEVEL SECURITY;
ALTER TABLE notebook_pages FORCE ROW LEVEL SECURITY;

CREATE POLICY notebook_pages_student_isolation ON notebook_pages
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

ALTER TABLE video_bookmarks ENABLE ROW LEVEL SECURITY;
ALTER TABLE video_bookmarks FORCE ROW LEVEL SECURITY;

CREATE POLICY video_bookmarks_student_isolation ON video_bookmarks
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE notebook_pages TO publicaplus_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE video_bookmarks TO publicaplus_app;
