CREATE TABLE IF NOT EXISTS reminders (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    title VARCHAR(200) NOT NULL,
    description VARCHAR(1000) NOT NULL DEFAULT '',
    course_name VARCHAR(120) NULL,
    type__value VARCHAR(50) NOT NULL,
    scheduled_for TIMESTAMPTZ NOT NULL,
    completed BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NULL,
    CONSTRAINT pk_reminders PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_reminders_student_id
    ON reminders (student_id);

CREATE INDEX IF NOT EXISTS ix_reminders_scheduled_for
    ON reminders (scheduled_for);

ALTER TABLE reminders ENABLE ROW LEVEL SECURITY;
ALTER TABLE reminders FORCE ROW LEVEL SECURITY;

CREATE POLICY reminders_student_isolation ON reminders
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE reminders TO publicaplus_app;
