import { expect, test, type Page } from '@playwright/test';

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

interface MockApiState {
  reminders: ReminderDTO[];
  lastPostBody: Record<string, unknown> | null;
  lastPutRequest: { id: string; body: Record<string, unknown> } | null;
  lastDeletedId: string | null;
}

async function setupRemindersApiMock(
  page: Page,
  initialReminders: ReminderDTO[] = []
): Promise<MockApiState> {
  const state: MockApiState = {
    reminders: initialReminders.map((item) => ({ ...item })),
    lastPostBody: null,
    lastPutRequest: null,
    lastDeletedId: null,
  };

  let sequence = 1;

  await page.route('**/api/v1/reminders**', async (route) => {
    const request = route.request();
    const method = request.method();
    const url = new URL(request.url());
    const matchById = url.pathname.match(/\/api\/v1\/reminders\/([^/]+)$/);
    const id = matchById ? decodeURIComponent(matchById[1]) : null;

    if (method === 'GET' && !id) {
      const typeParam = url.searchParams.get('type');
      const completedParam = url.searchParams.get('completed');

      const filtered = state.reminders.filter((item) => {
        if (typeParam && item.type !== typeParam) return false;
        if (completedParam !== null && String(item.completed) !== completedParam) {
          return false;
        }
        return true;
      });

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(filtered),
      });
      return;
    }

    if (method === 'POST' && !id) {
      const body = request.postDataJSON() as Record<string, unknown>;
      state.lastPostBody = body;

      const created: ReminderDTO = {
        id: `rem-e2e-${sequence++}`,
        studentId: 'student-e2e',
        title: String(body.title ?? ''),
        description: String(body.description ?? ''),
        courseName: (body.courseName as string | null) ?? null,
        type: body.type as ReminderType,
        scheduledFor: String(body.scheduledFor),
        completed: false,
        createdAt: new Date().toISOString(),
        updatedAt: null,
      };
      state.reminders = [created, ...state.reminders];

      await route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify(created),
      });
      return;
    }

    if (method === 'PUT' && id) {
      const body = request.postDataJSON() as Record<string, unknown>;
      state.lastPutRequest = { id, body };

      const existing = state.reminders.find((item) => item.id === id);
      if (!existing) {
        await route.fulfill({ status: 404 });
        return;
      }

      const updated: ReminderDTO = {
        ...existing,
        title: String(body.title),
        description: String(body.description ?? ''),
        courseName: (body.courseName as string | null) ?? null,
        type: body.type as ReminderType,
        scheduledFor: String(body.scheduledFor),
        completed: Boolean(body.completed),
        updatedAt: new Date().toISOString(),
      };

      state.reminders = state.reminders.map((item) =>
        item.id === id ? updated : item
      );

      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(updated),
      });
      return;
    }

    if (method === 'DELETE' && id) {
      state.lastDeletedId = id;
      state.reminders = state.reminders.filter((item) => item.id !== id);
      await route.fulfill({ status: 204 });
      return;
    }

    await route.fallback();
  });

  return state;
}

function createSampleExamReminder(): ReminderDTO {
  return {
    id: 'rem-fvv-p1',
    studentId: 'student-e2e',
    title: 'P1 — Funções de Várias Variáveis',
    description: 'Revisar derivadas parciais, gradiente e plano tangente.',
    courseName: 'FVV',
    type: 'EXAM',
    scheduledFor: new Date(Date.now() + 5 * 24 * 60 * 60 * 1000).toISOString(),
    completed: false,
    createdAt: new Date().toISOString(),
    updatedAt: null,
  };
}

test.describe('Reminders Board (Slice 1)', () => {
  test('1. renders clean global header with breadcrumb and toggles side menu drawer', async ({
    page,
  }) => {
    await setupRemindersApiMock(page, [createSampleExamReminder()]);

    await page.goto('/reminders');

    const header = page.locator('header').first();
    await expect(header.getByRole('button', { name: 'Abrir menu lateral' })).toBeVisible();
    await expect(header.getByRole('link', { name: 'Publica+' })).toBeVisible();
    await expect(
      header.getByRole('navigation', { name: 'Navegação estrutural' }).getByText('Lembretes')
    ).toBeVisible();

    // Ensure no repeated navigation pills exist inside the global header
    await expect(header.getByRole('link', { name: 'Lembretes' })).toHaveCount(0);
    await expect(header.getByRole('link', { name: 'Caderno' })).toHaveCount(0);

    // Open SideMenuDrawer
    await header.getByRole('button', { name: 'Abrir menu lateral' }).click();
    const drawer = page.getByRole('complementary', { name: 'Menu lateral principal' });
    await expect(drawer).toBeVisible();
    await expect(drawer.getByRole('link', { name: 'Lembretes' })).toBeVisible();

    // Close SideMenuDrawer
    await drawer.getByRole('button', { name: 'Fechar menu lateral' }).click();
    await expect(drawer).toBeHidden();
  });

  test('2. creates a new reminder from /reminders/new and displays it on /reminders', async ({
    page,
  }) => {
    const apiState = await setupRemindersApiMock(page, []);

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

    await page.getByRole('button', { name: 'Salvar Lembrete' }).click();

    await expect(page).toHaveURL(/\/reminders$/);
    expect(apiState.lastPostBody).not.toBeNull();
    expect(apiState.lastPostBody).not.toHaveProperty('id');
    expect(apiState.lastPostBody).toMatchObject({
      title: 'P1 — Funções de Várias Variáveis',
      courseName: 'FVV',
      type: 'EXAM',
      description: 'Revisar derivadas parciais, gradiente e plano tangente.',
    });

    const card = page
      .locator('article')
      .filter({ hasText: 'P1 — Funções de Várias Variáveis' });
    await expect(card).toBeVisible();
    await expect(card.getByText('Prova', { exact: true })).toBeVisible();
    await expect(card.getByText('FVV', { exact: true })).toBeVisible();
  });

  test('3. filters reminders by type (Prova, Lista empty state, Todos)', async ({
    page,
  }) => {
    await setupRemindersApiMock(page, [createSampleExamReminder()]);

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

  test('4. completes a reminder via full PUT payload and updates UI state', async ({
    page,
  }) => {
    const sample = createSampleExamReminder();
    const apiState = await setupRemindersApiMock(page, [sample]);

    await page.goto('/reminders');

    const card = page
      .locator('article')
      .filter({ hasText: sample.title });
    await expect(card).toBeVisible();

    await card.getByRole('button', { name: 'Concluir' }).click();

    await expect(card.getByText('Concluído', { exact: true })).toBeVisible();
    await expect(card.getByRole('button', { name: 'Concluir' })).toHaveCount(0);

    expect(apiState.lastPutRequest).not.toBeNull();
    expect(apiState.lastPutRequest?.id).toBe(sample.id);
    expect(apiState.lastPutRequest?.body).toEqual({
      title: sample.title,
      description: sample.description,
      courseName: sample.courseName,
      type: sample.type,
      scheduledFor: sample.scheduledFor,
      completed: true,
    });
  });

  test('5. deletes a reminder via DELETE and removes it from the board', async ({
    page,
  }) => {
    const sample = createSampleExamReminder();
    const apiState = await setupRemindersApiMock(page, [sample]);

    await page.goto('/reminders');

    const card = page
      .locator('article')
      .filter({ hasText: sample.title });
    await expect(card).toBeVisible();

    await card.getByRole('button', { name: `Excluir lembrete ${sample.title}` }).click();

    await expect(card).toHaveCount(0);
    await expect(page.getByText('Nenhum lembrete encontrado')).toBeVisible();
    expect(apiState.lastDeletedId).toBe(sample.id);
  });
});
