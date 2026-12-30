INSERT INTO notebook_pages (
    id,
    student_id,
    course_code,
    concept_title,
    scene_json,
    latex_blocks_json,
    video_url,
    video_timestamp_seconds,
    updated_at
)
VALUES (
    '33333333-3333-3333-3333-333333333331',
    '22222222-2222-2222-2222-222222222222',
    'BCJ0204',
    'Teorema Fundamental do Calculo',
    '{"elements":[],"appState":{"viewBackgroundColor":"#ffffff"}}'::jsonb,
    '[{"id":"blk-1","label":"Teorema Fundamental","expression":"\\int_a^b f(x)\\,dx = F(b) - F(a)"}]'::jsonb,
    'https://www.youtube.com/watch?v=rfG8ce4nNh0',
    245,
    NOW()
)
ON CONFLICT (id) DO NOTHING;

INSERT INTO video_bookmarks (
    id,
    student_id,
    notebook_page_id,
    course_code,
    video_url,
    title,
    timestamp_seconds,
    concept_note,
    created_at,
    updated_at
)
VALUES
(
    '44444444-4444-4444-4444-444444444441',
    '22222222-2222-2222-2222-222222222222',
    '33333333-3333-3333-3333-333333333331',
    'BCJ0204',
    'https://www.youtube.com/watch?v=rfG8ce4nNh0',
    'Intuicao geometrica da integral',
    120,
    'Area sob a curva aproximada por soma de Riemann.',
    NOW(),
    NOW()
),
(
    '44444444-4444-4444-4444-444444444442',
    '22222222-2222-2222-2222-222222222222',
    '33333333-3333-3333-3333-333333333331',
    'BCJ0204',
    'https://www.youtube.com/watch?v=rfG8ce4nNh0',
    'Conexao derivada e antiderivada',
    245,
    'Demonstracao de F''(x) = f(x) para funcoes continuas.',
    NOW(),
    NOW()
)
ON CONFLICT (id) DO NOTHING;
