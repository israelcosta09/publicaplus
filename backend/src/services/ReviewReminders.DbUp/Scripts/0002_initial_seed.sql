INSERT INTO reminders (
    id,
    student_id,
    title,
    description,
    course_name,
    type__value,
    scheduled_for,
    completed,
    created_at
)
VALUES (
    '11111111-1111-1111-1111-111111111111',
    '22222222-2222-2222-2222-222222222222',
    'Initial Calculus Review',
    'Review limits, derivatives, and fundamental theorem of calculus.',
    'Funcoes de Uma Variavel',
    'REVIEW',
    NOW() + INTERVAL '1 day',
    FALSE,
    NOW()
)
ON CONFLICT (id) DO NOTHING;
