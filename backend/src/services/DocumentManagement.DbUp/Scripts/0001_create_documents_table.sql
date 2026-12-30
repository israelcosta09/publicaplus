CREATE TABLE IF NOT EXISTS stored_documents (
    id UUID NOT NULL,
    student_id UUID NOT NULL,
    category__value VARCHAR(40) NOT NULL,
    file_name VARCHAR(255) NOT NULL,
    content_type VARCHAR(150) NOT NULL,
    size_bytes BIGINT NOT NULL,
    storage_key VARCHAR(500) NOT NULL,
    expires_at TIMESTAMPTZ NULL,
    disposed_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT pk_stored_documents PRIMARY KEY (id),
    CONSTRAINT uq_stored_documents_storage_key UNIQUE (storage_key)
);

CREATE INDEX IF NOT EXISTS ix_stored_documents_student_id
    ON stored_documents (student_id);

CREATE INDEX IF NOT EXISTS ix_stored_documents_category
    ON stored_documents (category__value);

ALTER TABLE stored_documents ENABLE ROW LEVEL SECURITY;
ALTER TABLE stored_documents FORCE ROW LEVEL SECURITY;

CREATE POLICY stored_documents_student_isolation ON stored_documents
    USING (student_id = current_setting('app.current_student_id', true)::uuid)
    WITH CHECK (student_id = current_setting('app.current_student_id', true)::uuid);

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END $$;

GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE stored_documents TO publicaplus_app;
