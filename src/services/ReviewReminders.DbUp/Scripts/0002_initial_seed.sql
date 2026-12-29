INSERT INTO reminders (
    id,
    student_id,
    title,
    description,
    type__value,
    scheduled_for,
    completed,
    created_at
)
VALUES (
    '11111111-1111-1111-1111-111111111111',
    '22222222-2222-2222-2222-222222222222',
    'Initial Constitutional Law Review',
    'Review fundamental principles of the Federal Constitution (Articles 1 to 4).',
    'SPACED_REPETITION',
    NOW() + INTERVAL '1 day',
    FALSE,
    NOW()
)
ON CONFLICT (id) DO NOTHING;
