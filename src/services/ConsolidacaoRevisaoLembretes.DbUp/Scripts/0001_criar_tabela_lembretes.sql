CREATE TABLE IF NOT EXISTS lembretes (
    id UUID PRIMARY KEY,
    aluno_id UUID NOT NULL,
    titulo VARCHAR(200) NOT NULL,
    descricao VARCHAR(1000) NOT NULL DEFAULT '',
    tipo VARCHAR(50) NOT NULL,
    agendado_para TIMESTAMPTZ NOT NULL,
    concluido BOOLEAN NOT NULL DEFAULT FALSE,
    criado_em TIMESTAMPTZ NOT NULL,
    atualizado_em TIMESTAMPTZ NULL
);

CREATE INDEX IF NOT EXISTS idx_lembretes_aluno_agendado
    ON lembretes (aluno_id, agendado_para);
