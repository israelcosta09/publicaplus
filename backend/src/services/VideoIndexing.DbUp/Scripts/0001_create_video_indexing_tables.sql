CREATE TABLE IF NOT EXISTS indexed_videos (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    concept_title VARCHAR(200) NOT NULL,
    video_url VARCHAR(1000) NOT NULL,
    video_title VARCHAR(200) NOT NULL,
    timestamp_seconds INTEGER NOT NULL DEFAULT 0,
    note VARCHAR(2000) NOT NULL DEFAULT '',
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_indexed_videos PRIMARY KEY (id),
    CONSTRAINT ck_indexed_videos_timestamp_seconds_non_negative CHECK (timestamp_seconds >= 0)
);

CREATE INDEX IF NOT EXISTS ix_indexed_videos_student_id
    ON indexed_videos (student_id);

CREATE INDEX IF NOT EXISTS ix_indexed_videos_course_code
    ON indexed_videos (course_code);

ALTER TABLE indexed_videos ENABLE ROW LEVEL SECURITY;
ALTER TABLE indexed_videos FORCE ROW LEVEL SECURITY;

CREATE POLICY indexed_videos_student_isolation ON indexed_videos
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE indexed_videos TO publicaplus_app;
