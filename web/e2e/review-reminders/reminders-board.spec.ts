import { expect, test, type APIRequestContext } from '@playwright/test';

type ReminderType = 'EXAM' | 'REVIEW' | 'DELIVERY' | 'LIST';

interface ReminderDTO {
  id: string;
  studentId: string;
  title: string;
  description: string;
  courseName: string | null;
  type: ReminderType;
  scheduledFor: string;
  completed: boolean;
  createdAt: string;
  updatedAt: string | null;
}

const RAW_API_BASE_URL =
  process.env.VITE_API_BASE_URL ?? 'http://localhost:5101/api/v1';
const API_BASE_URL = RAW_API_BASE_URL.endsWith('/api/v1')
  ? RAW_API_BASE_URL
  : `${RAW_API_BASE_URL.replace(/\/$/, '')}/api/v1`;

async function clearAllReminders(request: APIRequestContext): Promise<void> {
  const listRes = await request.get(`${API_BASE_URL}/reminders`);
  expect(listRes.status()).toBe(200);
  const items = (await listRes.json()) as ReminderDTO[];
  for (const item of items) {
    const delRes = await request.delete(`${API_BASE_URL}/reminders/${item.id}`);
    expect(delRes.status()).toBe(204);
  }
}

async function seedExamReminder(
  request: APIRequestContext
): Promise<ReminderDTO> {
  const res = await request.post(`${API_BASE_URL}/reminders`, {
    data: {
      title: 'P1 — Funções de Várias Variáveis',
      description: 'Revisar derivadas parciais, gradiente e plano tangente.',
      courseName: 'FVV',
      type: 'EXAM',
      scheduledFor: new Date(
        Date.now() + 5 * 24 * 60 * 60 * 1000
      ).toISOString(),
    },
  });
  expect(res.status()).toBe(201);
  return (await res.json()) as ReminderDTO;
}

test.describe('Reminders Board (Slice 1 — Real API + PostgreSQL)', () => {
  test.beforeEach(async ({ request }) => {
    await clearAllReminders(request);
  });

  test('1. renders clean global header with breadcrumb and toggles side menu drawer', async ({
    page,
    request,
  }) => {
    await seedExamReminder(request);

    const listResponsePromise = page.waitForResponse(
      (res) =>
        res.url().startsWith(`${API_BASE_URL}/reminders`) &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.goto('/reminders');
    await listResponsePromise;

    const header = page.locator('header').first();
    await expect(
      header.getByRole('button', { name: 'Abrir menu lateral' })
    ).toBeVisible();
    await expect(header.getByRole('link', { name: 'Publica+' })).toBeVisible();
    await expect(
      header
        .getByRole('navigation', { name: 'Navegação estrutural' })
        .getByText('Lembretes')
    ).toBeVisible();

    // Ensure no repeated navigation pills exist inside the global header
    await expect(header.getByRole('link', { name: 'Lembretes' })).toHaveCount(
      0
    );
    await expect(header.getByRole('link', { name: 'Caderno' })).toHaveCount(0);

    // Open SideMenuDrawer
    await header.getByRole('button', { name: 'Abrir menu lateral' }).click();
    const drawer = page.getByRole('complementary', {
      name: 'Menu lateral principal',
    });
    await expect(drawer).toBeVisible();
    await expect(drawer.getByRole('link', { name: 'Lembretes' })).toBeVisible();

    // Close SideMenuDrawer
    await drawer.getByRole('button', { name: 'Fechar menu lateral' }).click();
    await expect(drawer).toBeHidden();
  });

  test('2. creates a new reminder from /reminders/new and persists it in PostgreSQL', async ({
    page,
  }) => {
    await page.goto('/reminders');
    await page.getByRole('button', { name: 'Novo Lembrete' }).first().click();

    await expect(page).toHaveURL(/\/reminders\/new$/);

    await page.getByLabel('Título').fill('P1 — Funções de Várias Variáveis');
    await page.getByLabel('Disciplina (opcional)').fill('FVV');
    await page.getByLabel('Data e Hora').fill('2026-12-31T10:00');
    await page.getByRole('button', { name: 'Prova' }).click();
    await page
      .getByLabel('Descrição')
      .fill('Revisar derivadas parciais, gradiente e plano tangente.');

    const createResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/reminders` &&
        res.request().method() === 'POST'
    );

    await page.getByRole('button', { name: 'Salvar Lembrete' }).click();

    const createResponse = await createResponsePromise;
    expect(createResponse.status()).toBe(201);
    const created = (await createResponse.json()) as ReminderDTO;
    expect(created.id).toBeTruthy();
    expect(created.title).toBe('P1 — Funções de Várias Variáveis');
    expect(created.courseName).toBe('FVV');
    expect(created.type).toBe('EXAM');

    await expect(page).toHaveURL(/\/reminders$/);

    const card = page
      .locator('article')
      .filter({ hasText: 'P1 — Funções de Várias Variáveis' });
    await expect(card).toBeVisible();
    await expect(card.getByText('Prova', { exact: true })).toBeVisible();
    await expect(card.getByText('FVV', { exact: true })).toBeVisible();
  });

  test('3. filters reminders by type (Prova, Lista empty state, Todos)', async ({
    page,
    request,
  }) => {
    await seedExamReminder(request);

    await page.goto('/reminders');

    const filterNav = page.getByRole('navigation', {
      name: 'Filtrar lembretes por tipo',
    });

    // Filter by Prova -> shows card
    await filterNav.getByRole('button', { name: 'Prova' }).click();
    await expect(
      page.getByText('P1 — Funções de Várias Variáveis')
    ).toBeVisible();

    // Filter by Lista -> shows clean empty state
    await filterNav.getByRole('button', { name: 'Lista' }).click();
    await expect(page.getByText('Nenhum lembrete encontrado')).toBeVisible();
    await expect(
      page.getByText('P1 — Funções de Várias Variáveis')
    ).toHaveCount(0);

    // Back to Todos -> shows card again
    await filterNav.getByRole('button', { name: 'Todos' }).click();
    await expect(
      page.getByText('P1 — Funções de Várias Variáveis')
    ).toBeVisible();
  });

  test('4. completes a reminder via real PUT and updates UI state', async ({
    page,
    request,
  }) => {
    const sample = await seedExamReminder(request);

    await page.goto('/reminders');

    const card = page.locator('article').filter({ hasText: sample.title });
    await expect(card).toBeVisible();

    const updateResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/reminders/${sample.id}` &&
        res.request().method() === 'PUT'
    );

    await card.getByRole('button', { name: 'Concluir' }).click();

    const updateResponse = await updateResponsePromise;
    expect(updateResponse.status()).toBe(200);
    const updated = (await updateResponse.json()) as ReminderDTO;
    expect(updated.completed).toBe(true);

    await expect(card.getByText('Concluído', { exact: true })).toBeVisible();
    await expect(card.getByRole('button', { name: 'Concluir' })).toHaveCount(0);
  });

  test('5. deletes a reminder via real DELETE and removes it from PostgreSQL', async ({
    page,
    request,
  }) => {
    const sample = await seedExamReminder(request);

    await page.goto('/reminders');

    const card = page.locator('article').filter({ hasText: sample.title });
    await expect(card).toBeVisible();

    const deleteResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/reminders/${sample.id}` &&
        res.request().method() === 'DELETE'
    );

    await card
      .getByRole('button', { name: `Excluir lembrete ${sample.title}` })
      .click();

    const deleteResponse = await deleteResponsePromise;
    expect(deleteResponse.status()).toBe(204);

    await expect(card).toHaveCount(0);
    await expect(page.getByText('Nenhum lembrete encontrado')).toBeVisible();
  });

  test('6. blocks invalid form submission on /reminders/new and returns 400 Bad Request from API', async ({
    page,
    request,
  }) => {
    await page.goto('/reminders/new');
    await expect(page).toHaveURL(/\/reminders\/new$/);

    const titleInput = page.getByLabel('Título');
    const submitButton = page.getByRole('button', { name: 'Salvar Lembrete' });

    // Empty title blocks submission
    await expect(titleInput).toHaveValue('');
    await expect(submitButton).toBeDisabled();

    // Whitespace-only title also keeps submission blocked
    await titleInput.fill('   ');
    await expect(submitButton).toBeDisabled();

    // Native HTML5 required validation reports invalid when empty
    await titleInput.fill('');
    const isValid = await titleInput.evaluate(
      (el: HTMLInputElement) => el.validity.valid
    );
    expect(isValid).toBe(false);

    // Direct real API call with empty title returns 400 Bad Request from EntityInputFormatter
    const badRes = await request.post(`${API_BASE_URL}/reminders`, {
      data: {
        title: '',
        description: 'Payload inválido sem título.',
        courseName: 'FVV',
        type: 'EXAM',
        scheduledFor: new Date(
          Date.now() + 2 * 24 * 60 * 60 * 1000
        ).toISOString(),
      },
    });
    expect(badRes.status()).toBe(400);
  });

  test('7. edits an existing reminder via /reminders/$id/edit and persists changes', async ({
    page,
    request,
  }) => {
    const sample = await seedExamReminder(request);

    await page.goto('/reminders');

    const card = page.locator('article').filter({ hasText: sample.title });
    await expect(card).toBeVisible();

    await card.getByRole('button', { name: 'Editar lembrete' }).click();
    await expect(page).toHaveURL(new RegExp(`/reminders/${sample.id}/edit$`));

    const titleInput = page.getByLabel('Título');
    const descriptionInput = page.getByLabel('Descrição');

    await expect(titleInput).toHaveValue(sample.title);
    await expect(descriptionInput).toHaveValue(sample.description);

    const updatedTitle = 'P1 — Funções de Várias Variáveis (Atualizada)';
    const updatedDescription =
      'Revisar derivadas parciais, regra da cadeia e multiplicadores de Lagrange.';

    await titleInput.fill(updatedTitle);
    await descriptionInput.fill(updatedDescription);

    const updateResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/reminders/${sample.id}` &&
        res.request().method() === 'PUT'
    );

    await page.getByRole('button', { name: 'Salvar Alterações' }).click();

    const updateResponse = await updateResponsePromise;
    expect(updateResponse.status()).toBe(200);
    const updated = (await updateResponse.json()) as ReminderDTO;
    expect(updated.title).toBe(updatedTitle);
    expect(updated.description).toBe(updatedDescription);

    await expect(page).toHaveURL(/\/reminders$/);
    const updatedCard = page.locator('article').filter({ hasText: updatedTitle });
    await expect(updatedCard).toBeVisible();
    await expect(updatedCard.getByText(updatedDescription)).toBeVisible();
  });

  test('8. enforces PostgreSQL RLS isolation between two distinct students', async ({
    request,
  }) => {
    const studentA = '11111111-1111-1111-1111-111111111111';
    const studentB = '33333333-3333-3333-3333-333333333333';

    const createRes = await request.post(`${API_BASE_URL}/reminders`, {
      headers: { 'X-Dev-Student-Id': studentA },
      data: {
        title: 'Lembrete Privado do Aluno A',
        description: 'Apenas o Aluno A deve enxergar este lembrete via RLS.',
        courseName: 'Álgebra Linear',
        type: 'REVIEW',
        scheduledFor: new Date(
          Date.now() + 3 * 24 * 60 * 60 * 1000
        ).toISOString(),
      },
    });
    expect(createRes.status()).toBe(201);
    const createdA = (await createRes.json()) as ReminderDTO;
    expect(createdA.studentId).toBe(studentA);

    // Student B listing must NOT include Student A's reminder
    const listBRes = await request.get(`${API_BASE_URL}/reminders`, {
      headers: { 'X-Dev-Student-Id': studentB },
    });
    expect(listBRes.status()).toBe(200);
    const listB = (await listBRes.json()) as ReminderDTO[];
    expect(listB.some((item) => item.id === createdA.id)).toBe(false);

    // Student B fetching Student A's reminder by ID must return 404 Not Found
    const getBRes = await request.get(
      `${API_BASE_URL}/reminders/${createdA.id}`,
      {
        headers: { 'X-Dev-Student-Id': studentB },
      }
    );
    expect(getBRes.status()).toBe(404);

    // Student B deleting Student A's reminder must return 404 Not Found
    const delBRes = await request.delete(
      `${API_BASE_URL}/reminders/${createdA.id}`,
      {
        headers: { 'X-Dev-Student-Id': studentB },
      }
    );
    expect(delBRes.status()).toBe(404);

    // Student A's reminder must remain intact (200 OK)
    const getARes = await request.get(
      `${API_BASE_URL}/reminders/${createdA.id}`,
      {
        headers: { 'X-Dev-Student-Id': studentA },
      }
    );
    expect(getARes.status()).toBe(200);
    const fetchedA = (await getARes.json()) as ReminderDTO;
    expect(fetchedA.id).toBe(createdA.id);
    expect(fetchedA.title).toBe('Lembrete Privado do Aluno A');

    // Clean up as Student A
    const delARes = await request.delete(
      `${API_BASE_URL}/reminders/${createdA.id}`,
      {
        headers: { 'X-Dev-Student-Id': studentA },
      }
    );
    expect(delARes.status()).toBe(204);
  });
});
