CREATE TABLE IF NOT EXISTS curated_courses (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    course_name VARCHAR(200) NOT NULL,
    quarter VARCHAR(40) NOT NULL,
    syllabus_source__value VARCHAR(40) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_curated_courses PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_curated_courses_student_id
    ON curated_courses (student_id);

CREATE TABLE IF NOT EXISTS course_concepts (
    id UUID NOT NULL,
    curated_course_id UUID NOT NULL,
    student_id UUID NOT NULL,
    title VARCHAR(200) NOT NULL,
    order_index INTEGER NOT NULL,
    confirmed BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT pk_course_concepts PRIMARY KEY (id),
    CONSTRAINT fk_course_concepts_curated_courses_curated_course_id
        FOREIGN KEY (curated_course_id)
        REFERENCES curated_courses (id)
        ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_course_concepts_student_id
    ON course_concepts (student_id);

CREATE INDEX IF NOT EXISTS ix_course_concepts_curated_course_id
    ON course_concepts (curated_course_id);

ALTER TABLE curated_courses ENABLE ROW LEVEL SECURITY;
ALTER TABLE curated_courses FORCE ROW LEVEL SECURITY;

CREATE POLICY curated_courses_student_isolation ON curated_courses
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

ALTER TABLE course_concepts ENABLE ROW LEVEL SECURITY;
ALTER TABLE course_concepts FORCE ROW LEVEL SECURITY;

CREATE POLICY course_concepts_student_isolation ON course_concepts
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE curated_courses TO publicaplus_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE course_concepts TO publicaplus_app;
