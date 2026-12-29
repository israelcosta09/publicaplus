INSERT INTO lembretes (
    id,
    aluno_id,
    titulo,
    descricao,
    tipo,
    agendado_para,
    concluido,
    criado_em
)
VALUES (
    '11111111-1111-1111-1111-111111111111',
    '22222222-2222-2222-2222-222222222222',
    'Revisão inicial de Direito Constitucional',
    'Revisar princípios fundamentais da Constituição Federal (Arts. 1º a 4º).',
    'REVISAO_ESPACADA',
    NOW() + INTERVAL '1 day',
    FALSE,
    NOW()
)
ON CONFLICT (id) DO NOTHING;
