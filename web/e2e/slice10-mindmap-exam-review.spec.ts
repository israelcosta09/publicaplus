import { expect, test, type Page } from '@playwright/test';

const RAW_API_BASE_URL =
  process.env.VITE_API_BASE_URL ?? 'http://localhost:5103/api/v1';
const API_BASE_URL = RAW_API_BASE_URL.endsWith('/api/v1')
  ? RAW_API_BASE_URL
  : `${RAW_API_BASE_URL.replace(/\/$/, '')}/api/v1`;

const OIDC_AUTHORITY = (
  process.env.VITE_OIDC_AUTHORITY ?? 'http://localhost:8080/realms/publicaplus'
).replace(/\/$/, '');

const STUDENT_A = {
  email: 'israel.costa@aluno.ufabc.edu.br',
  password: 'PublicaPlus123!',
};

interface MindMapNodeResponseDTO {
  id: string;
  courseCode: string;
  conceptTitle: string;
  masteryStatus: 'GAP' | 'IN_PROGRESS' | 'SOLID';
  parentNodeId?: string | null;
  notes?: string | null;
}

interface ExamReviewSessionResponseDTO {
  id: string;
  courseCode: string;
  title: string;
  status?: 'PLANNED' | 'IN_PROGRESS' | 'COMPLETED';
  completed?: boolean;
}

async function loginWithKeycloak(page: Page): Promise<void> {
  await page.goto('/login');
  await page
    .getByRole('button', { name: 'Entrar com conta institucional (Keycloak)' })
    .click();

  await page.waitForURL(
    new RegExp(
      `^${OIDC_AUTHORITY.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}/protocol/openid-connect/auth`
    )
  );

  await page.locator('#username').fill(STUDENT_A.email);
  await page.locator('#password').fill(STUDENT_A.password);
  await page.locator('#kc-login').click();

  await page.waitForURL(
    /\/(?:reminders|home|notebook|mindmap|exam-review|onboarding)?(?:\?.*)?$/,
    {
      timeout: 20000,
    }
  );
}

test.describe('Slice 10 — Dynamic Mind Map & Exam Review Mode (Real Keycloak + API + PostgreSQL)', () => {
  test('1. opens /mindmap, creates a concept node with GAP status (POST 201), and renders it in the Lacunas section', async ({
    page,
  }) => {
    await loginWithKeycloak(page);

    const listNodesPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/mindmap/nodes') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.goto('/mindmap');
    await page.waitForURL(/\/mindmap(?:\?.*)?$/);

    const listNodesResponse = await listNodesPromise;
    expect(listNodesResponse.status()).toBe(200);
    expect(listNodesResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const uniqueSuffix = Date.now();
    const courseCode = 'BCN0402';
    const conceptTitle = `Teorema de Stokes E2E ${uniqueSuffix}`;
    const notes = 'Revisar orientação de superfícies antes da P1.';

    await page.locator('#mindmap-course-code').fill(courseCode);
    await page.locator('#mindmap-concept-title').fill(conceptTitle);
    await page.locator('#mindmap-mastery-status').selectOption('GAP');
    await page.locator('#mindmap-notes').fill(notes);

    const createNodePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/mindmap/nodes') &&
        res.request().method() === 'POST'
    );

    await page.getByRole('button', { name: 'Adicionar Conceito' }).click();

    const createNodeResponse = await createNodePromise;
    expect(createNodeResponse.status()).toBe(201);
    const createdNode =
      (await createNodeResponse.json()) as MindMapNodeResponseDTO;
    expect(createdNode.id).toBeTruthy();
    expect(createdNode.courseCode).toBe(courseCode);
    expect(createdNode.conceptTitle).toBe(conceptTitle);
    expect(createdNode.masteryStatus).toBe('GAP');

    // Verify rendering inside the "Lacunas" column
    const gapsSection = page
      .locator('div')
      .filter({
        has: page.getByRole('heading', { name: 'Lacunas', exact: true }),
      })
      .filter({
        has: page.getByRole('heading', { name: conceptTitle, exact: true }),
      })
      .first();

    await expect(gapsSection).toBeVisible();
    await expect(
      gapsSection.getByRole('heading', { name: conceptTitle, exact: true })
    ).toBeVisible();
    await expect(gapsSection.getByText(notes).first()).toBeVisible();
  });

  test('2. navigates to /exam-review, creates a review session (POST 201), completes it (PUT 200), and verifies Concluída badge', async ({
    page,
  }) => {
    await loginWithKeycloak(page);

    const listSessionsPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/exam-review/sessions') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.goto('/exam-review');
    await page.waitForURL(/\/exam-review(?:\?.*)?$/);

    const listSessionsResponse = await listSessionsPromise;
    expect(listSessionsResponse.status()).toBe(200);
    expect(listSessionsResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const uniqueSuffix = Date.now();
    const courseCode = 'BCN0402';
    const sessionTitle = `Revisão P1 E2E ${uniqueSuffix}`;

    await page.locator('#exam-review-course').fill(courseCode);
    await page.locator('#exam-review-title').fill(sessionTitle);
    await page
      .locator('#exam-review-extra-concepts')
      .fill('Integrais de Linha, Teorema de Green');

    const createSessionPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/exam-review/sessions') &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: 'Criar Sessão de Revisão' })
      .click();

    const createSessionResponse = await createSessionPromise;
    expect(createSessionResponse.status()).toBe(201);
    const createdSession =
      (await createSessionResponse.json()) as ExamReviewSessionResponseDTO;
    expect(createdSession.id).toBeTruthy();
    expect(createdSession.courseCode).toBe(courseCode);
    expect(createdSession.title).toBe(sessionTitle);

    const sessionCard = page
      .locator('article')
      .filter({
        has: page.getByRole('heading', { name: sessionTitle, exact: true }),
      })
      .first();

    await expect(sessionCard).toBeVisible();

    const completeSessionPromise = page.waitForResponse(
      (res) =>
        res
          .url()
          .includes(`/api/v1/exam-review/sessions/${createdSession.id}/completion`) &&
        res.request().method() === 'PUT'
    );

    await sessionCard
      .getByRole('button', { name: 'Marcar Sessão como Concluída' })
      .click();

    const completeSessionResponse = await completeSessionPromise;
    expect(completeSessionResponse.status()).toBe(200);

    await expect(sessionCard.getByText('Concluída', { exact: true })).toBeVisible();
    await expect(
      sessionCard.getByRole('button', { name: 'Marcar Sessão como Concluída' })
    ).toHaveCount(0);
  });

  test('3. enforces JWT isolation (401 without token) on /api/v1/mindmap/nodes and /api/v1/exam-review/sessions', async ({
    request,
  }) => {
    const getMindMapRes = await request.get(`${API_BASE_URL}/mindmap/nodes`);
    expect(getMindMapRes.status()).toBe(401);

    const postMindMapRes = await request.post(`${API_BASE_URL}/mindmap/nodes`, {
      data: {
        courseCode: 'BCN0402',
        conceptTitle: 'Sem Token',
        masteryStatus: 'GAP',
      },
    });
    expect(postMindMapRes.status()).toBe(401);

    const getExamReviewRes = await request.get(
      `${API_BASE_URL}/exam-review/sessions`
    );
    expect(getExamReviewRes.status()).toBe(401);

    const postExamReviewRes = await request.post(
      `${API_BASE_URL}/exam-review/sessions`,
      {
        data: {
          courseCode: 'BCN0402',
          title: 'Sessão Sem Token',
          focusConceptsJson: '[]',
        },
      }
    );
    expect(postExamReviewRes.status()).toBe(401);
  });
});
