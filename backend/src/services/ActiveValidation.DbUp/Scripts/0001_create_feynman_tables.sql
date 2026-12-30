CREATE TABLE IF NOT EXISTS feynman_sessions (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    concept_title VARCHAR(200) NOT NULL,
    student_explanation TEXT NOT NULL DEFAULT '',
    clarity_score INTEGER NOT NULL DEFAULT 0,
    mastery_level__value VARCHAR(30) NOT NULL DEFAULT 'NEEDS_REVIEW',
    feedback_summary VARCHAR(2000) NOT NULL DEFAULT '',
    guiding_question VARCHAR(500) NOT NULL DEFAULT '',
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_feynman_sessions PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_feynman_sessions_student_id
    ON feynman_sessions (student_id);

CREATE INDEX IF NOT EXISTS ix_feynman_sessions_course_code
    ON feynman_sessions (course_code);

ALTER TABLE feynman_sessions ENABLE ROW LEVEL SECURITY;
ALTER TABLE feynman_sessions FORCE ROW LEVEL SECURITY;

CREATE POLICY feynman_sessions_student_isolation ON feynman_sessions
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE feynman_sessions TO publicaplus_app;
