CREATE TABLE IF NOT EXISTS mind_map_nodes (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    concept_title VARCHAR(200) NOT NULL,
    parent_node_id UUID NULL,
    mastery_status__value VARCHAR(30) NOT NULL DEFAULT 'IN_PROGRESS',
    notes VARCHAR(2000) NOT NULL DEFAULT '',
    updated_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_mind_map_nodes PRIMARY KEY (id),
    CONSTRAINT fk_mind_map_nodes_mind_map_nodes_parent_node_id
        FOREIGN KEY (parent_node_id)
        REFERENCES mind_map_nodes (id)
        ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS ix_mind_map_nodes_student_id
    ON mind_map_nodes (student_id);

CREATE INDEX IF NOT EXISTS ix_mind_map_nodes_course_code
    ON mind_map_nodes (course_code);

CREATE INDEX IF NOT EXISTS ix_mind_map_nodes_parent_node_id
    ON mind_map_nodes (parent_node_id);

ALTER TABLE mind_map_nodes ENABLE ROW LEVEL SECURITY;
ALTER TABLE mind_map_nodes FORCE ROW LEVEL SECURITY;

CREATE POLICY mind_map_nodes_student_isolation ON mind_map_nodes
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

CREATE TABLE IF NOT EXISTS exam_review_sessions (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    course_code VARCHAR(40) NOT NULL,
    title VARCHAR(200) NOT NULL,
    target_exam_date TIMESTAMPTZ NOT NULL,
    focus_concepts_json JSONB NOT NULL DEFAULT '[]'::jsonb,
    completed BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL,
    completed_at TIMESTAMPTZ NULL,
    CONSTRAINT pk_exam_review_sessions PRIMARY KEY (id)
);

CREATE INDEX IF NOT EXISTS ix_exam_review_sessions_student_id
    ON exam_review_sessions (student_id);

CREATE INDEX IF NOT EXISTS ix_exam_review_sessions_course_code
    ON exam_review_sessions (course_code);

CREATE INDEX IF NOT EXISTS ix_exam_review_sessions_target_exam_date
    ON exam_review_sessions (target_exam_date);

ALTER TABLE exam_review_sessions ENABLE ROW LEVEL SECURITY;
ALTER TABLE exam_review_sessions FORCE ROW LEVEL SECURITY;

CREATE POLICY exam_review_sessions_student_isolation ON exam_review_sessions
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE mind_map_nodes TO publicaplus_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE exam_review_sessions TO publicaplus_app;
