CREATE TABLE IF NOT EXISTS guided_exercises (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    concept_title VARCHAR(200) NOT NULL,
    prompt VARCHAR(4000) NOT NULL,
    expected_key_steps VARCHAR(4000) NOT NULL DEFAULT '',
    student_answer_text VARCHAR(8000) NULL,
    ocr_image_base64 TEXT NULL,
    diagnostic_feedback TEXT NULL,
    mastery_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_guided_exercises PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_guided_exercises_student_id
    ON guided_exercises (student_id);

CREATE INDEX IF NOT EXISTS ix_guided_exercises_course_code
    ON guided_exercises (course_code);

ALTER TABLE guided_exercises ENABLE ROW LEVEL SECURITY;
ALTER TABLE guided_exercises FORCE ROW LEVEL SECURITY;

CREATE POLICY guided_exercises_student_isolation ON guided_exercises
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE guided_exercises TO publicaplus_app;
