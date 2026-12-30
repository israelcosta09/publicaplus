CREATE TABLE IF NOT EXISTS catalog_courses (
    id uuid NOT NULL,
    code__value varchar(32) NOT NULL,
    name varchar(200) NOT NULL,
    category__value varchar(64) NOT NULL,
    credits__theory smallint NOT NULL,
    credits__practice smallint NOT NULL,
    credits__extension smallint NOT NULL,
    credits__individual smallint NOT NULL,
    offered_q1 boolean NOT NULL,
    offered_q2 boolean NOT NULL,
    offered_q3 boolean NOT NULL,
    reallocation_priority smallint NULL,
    course_classifications varchar(500) NULL,
    syllabus text NULL,
    CONSTRAINT pk_catalog_courses PRIMARY KEY (id),
    CONSTRAINT uq_catalog_courses_code UNIQUE (code__value)
);

CREATE INDEX IF NOT EXISTS ix_catalog_courses_category__value
    ON catalog_courses (category__value);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'publicaplus_app') THEN
        CREATE ROLE publicaplus_app LOGIN PASSWORD 'publicaplus_app';
    END IF;
END
$$;

GRANT SELECT ON TABLE catalog_courses TO publicaplus_app;
