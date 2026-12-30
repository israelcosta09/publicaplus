CREATE TABLE IF NOT EXISTS adjustment_history_entries (
    id UUID NOT NULL,
    degree_plan_id UUID NOT NULL,
    student_id UUID NOT NULL,
    action_type VARCHAR(20) NOT NULL,
    reason_status VARCHAR(20) NOT NULL,
    course_code__value VARCHAR(20) NOT NULL,
    course_name VARCHAR(200) NOT NULL,
    origin_quarter__value VARCHAR(10) NOT NULL,
    target_quarter__value VARCHAR(10) NOT NULL,
    chain_details TEXT NOT NULL,
    undo_snapshot_json JSONB NOT NULL DEFAULT '{}'::jsonb,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_adjustment_history_entries PRIMARY KEY (id),
    CONSTRAINT fk_adjustment_history_entries_degree_plans_degree_plan_id
        FOREIGN KEY (degree_plan_id) REFERENCES degree_plans (id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS ix_adjustment_history_entries_student_id
    ON adjustment_history_entries (student_id);

CREATE INDEX IF NOT EXISTS ix_adjustment_history_entries_degree_plan_id
    ON adjustment_history_entries (degree_plan_id);

ALTER TABLE adjustment_history_entries ENABLE ROW LEVEL SECURITY;
ALTER TABLE adjustment_history_entries FORCE ROW LEVEL SECURITY;

CREATE POLICY adjustment_history_entries_student_isolation ON adjustment_history_entries
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE adjustment_history_entries TO publicaplus_app;
