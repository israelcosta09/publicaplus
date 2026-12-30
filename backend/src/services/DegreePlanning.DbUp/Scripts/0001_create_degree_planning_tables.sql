CREATE TABLE IF NOT EXISTS degree_plans (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    interdisciplinary_degree__value VARCHAR(10) NOT NULL,
    specific_degree VARCHAR(150) NOT NULL,
    current_quarter__value VARCHAR(10) NOT NULL,
    onboarding_mode__value VARCHAR(20) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NULL,
    CONSTRAINT pk_degree_plans PRIMARY KEY (id),
    CONSTRAINT uq_degree_plans_student_id UNIQUE (student_id)
);

CREATE TABLE IF NOT EXISTS planned_courses (
    id UUID NOT NULL,
    degree_plan_id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code__value VARCHAR(20) NOT NULL,
    course_name VARCHAR(200) NOT NULL,
    quarter__value VARCHAR(10) NOT NULL,
    status__value VARCHAR(20) NOT NULL,
    grade__value VARCHAR(5) NULL,
    credits__theory INTEGER NOT NULL DEFAULT 0,
    credits__practice INTEGER NOT NULL DEFAULT 0,
    credits__extension INTEGER NOT NULL DEFAULT 0,
    credits__individual INTEGER NOT NULL DEFAULT 0,
    CONSTRAINT pk_planned_courses PRIMARY KEY (id),
    CONSTRAINT fk_planned_courses_degree_plans_degree_plan_id
        FOREIGN KEY (degree_plan_id) REFERENCES degree_plans (id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_planned_courses_student_id
    ON planned_courses (student_id);

ALTER TABLE degree_plans ENABLE ROW LEVEL SECURITY;
ALTER TABLE degree_plans FORCE ROW LEVEL SECURITY;

CREATE POLICY degree_plans_student_isolation ON degree_plans
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

ALTER TABLE planned_courses ENABLE ROW LEVEL SECURITY;
ALTER TABLE planned_courses FORCE ROW LEVEL SECURITY;

CREATE POLICY planned_courses_student_isolation ON planned_courses
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE degree_plans TO publicaplus_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE planned_courses TO publicaplus_app;
