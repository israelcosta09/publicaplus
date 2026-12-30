import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { expect, test, type APIRequestContext, type Page } from '@playwright/test';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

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
  name: 'Israel Costa',
};

const STUDENT_B = {
  email: 'student.b@ufabc.edu.br',
  password: 'PublicaPlus123!',
  name: 'Bruno Souza',
};

async function loginViaKeycloak(page: Page, email: string, password: string) {
  await page.goto('/login');
  await page
    .getByRole('button', { name: 'Entrar com conta institucional (Keycloak)' })
    .click();

  await page.waitForURL(
    new RegExp(
      `^${OIDC_AUTHORITY.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}/protocol/openid-connect/auth`
    )
  );

  await page.locator('#username').fill(email);
  await page.locator('#password').fill(password);
  await page.locator('#kc-login').click();
}

async function fetchKeycloakAccessToken(
  request: APIRequestContext,
  username: string,
  password: string
): Promise<string> {
  const tokenRes = await request.post(
    `${OIDC_AUTHORITY}/protocol/openid-connect/token`,
    {
      form: {
        grant_type: 'password',
        client_id: 'publicaplus-web',
        username,
        password,
      },
    }
  );
  expect(tokenRes.status()).toBe(200);
  const body = (await tokenRes.json()) as { access_token?: string };
  expect(body.access_token).toBeTruthy();
  return body.access_token!;
}

async function ensureStudentAHasPopulatedPlan(page: Page) {
  await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
  await page.waitForURL(/\/(onboarding)?$/, { timeout: 20000 });

  if (!page.url().endsWith('/onboarding')) {
    // Wait briefly in case HomePage redirects to /onboarding after 404 on GET /degree-plan
    await page
      .waitForURL(/\/onboarding$/, { timeout: 4000 })
      .catch(() => undefined);
  }

  if (page.url().endsWith('/onboarding')) {
    const fixturePath = path.join(
      __dirname,
      'degree-planning',
      'fixtures',
      'sigaa-historico-real-ufabc.pdf'
    );
    await page.locator('#sigaa-file').setInputFiles(fixturePath);

    const importPromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan/sigaa-imports` &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: 'Montar Grade com Histórico SIGAA' })
      .click();

    const importRes = await importPromise;
    expect(importRes.status()).toBe(201);
    await page.waitForURL(/\/$/, { timeout: 20000 });
  }
}

test.describe('Slice 5 — Degree Matrix, CR/CA/CP, Chain Reallocation & History (100% Real Full-Stack)', () => {
  test.use({ viewport: { width: 1280, height: 800 } });

  test('1. Displays Degree Matrix (/planning) with CR, CA, CP cards, BC&T / Aero / Total progress bars, and quarter grid', async ({
    page,
  }) => {
    await ensureStudentAHasPopulatedPlan(page);

    const planPromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan` &&
        res.request().method() === 'GET'
    );
    const summaryPromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan/summary` &&
        res.request().method() === 'GET'
    );

    await page.goto('/planning');
    await page.waitForURL(/\/planning$/);

    const [planRes, summaryRes] = await Promise.all([
      planPromise,
      summaryPromise,
    ]);
    expect(planRes.status()).toBe(200);
    expect(summaryRes.status()).toBe(200);
    expect(summaryRes.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    await expect(
      page.getByRole('heading', { name: 'Matriz e Progresso' })
    ).toBeVisible();

    // Academic coefficient cards (CR, CA, CP)
    await expect(page.getByText('CR · Coeficiente de Rendimento')).toBeVisible();
    await expect(page.getByText('CA · Coeficiente Acadêmico')).toBeVisible();
    await expect(page.getByText('CP · Coeficiente de Progressão')).toBeVisible();

    // Credit integration progress bars (BC&T, Eng. Aeroespacial, Total)
    await expect(
      page.getByRole('heading', { name: 'Integralização de Créditos' })
    ).toBeVisible();
    await expect(page.getByText(/BC&T \(\d+ cr\)/)).toBeVisible();
    await expect(page.getByText(/Eng\. Aeroespacial \(\d+ cr\)/)).toBeVisible();
    await expect(page.getByText(/Total \(\d+ cr\)/)).toBeVisible();

    // Quarter matrix and action links
    await expect(
      page.getByRole('heading', { name: 'Matriz por Quadrimestre' })
    ).toBeVisible();
    await expect(page.getByRole('link', { name: 'Lançar Nota' })).toBeVisible();
    await expect(
      page.getByRole('link', { name: 'Histórico de Ajustes' })
    ).toBeVisible();
    expect(await page.locator('article').count()).toBeGreaterThanOrEqual(4);
  });

  test('2. Records FAILED (F) grade in /planning/grade, shows automatic reallocation preview, and persists status update', async ({
    page,
  }) => {
    await ensureStudentAHasPopulatedPlan(page);

    await page.goto('/planning/grade');
    await page.waitForURL(/\/planning\/grade$/);

    await expect(
      page.getByRole('heading', { name: 'Lançar Nota e Realocação' })
    ).toBeVisible();

    const courseSelect = page.locator('#course-select');
    await expect(courseSelect).toBeVisible();
    const firstOptionValue = await courseSelect
      .locator('option')
      .first()
      .getAttribute('value');
    expect(firstOptionValue).toBeTruthy();

    // Select FAILED status -> automatically selects grade 'F' and shows reallocation preview
    await page.getByRole('button', { name: /Reprovada/ }).click();

    await expect(
      page.getByText('Prévia da Realocação Automática')
    ).toBeVisible();
    await expect(
      page.getByText(/realocada automaticamente para o próximo quadrimestre disponível/)
    ).toBeVisible();

    // Explicitly ensure grade F is selected
    await page.getByRole('button', { name: 'F', exact: true }).click();

    const updateStatusPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/degree-plan/courses/') &&
        res.url().endsWith('/status') &&
        res.request().method() === 'PUT'
    );

    await page
      .getByRole('button', { name: 'Confirmar Nota e Realocar' })
      .click();

    const updateRes = await updateStatusPromise;
    expect(updateRes.status()).toBe(200);

    await expect(
      page.getByText(
        'Situação registrada e realocação automática aplicada com sucesso.'
      )
    ).toBeVisible();
  });

  test('3. Displays adjustment history in /planning/history and reverts the last adjustment via LIFO', async ({
    page,
  }) => {
    await ensureStudentAHasPopulatedPlan(page);

    const historyPromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan/history` &&
        res.request().method() === 'GET'
    );

    await page.goto('/planning/history');
    await page.waitForURL(/\/planning\/history$/);

    const historyRes = await historyPromise;
    expect(historyRes.status()).toBe(200);

    await expect(
      page.getByRole('heading', { name: 'Histórico de Ajustes' })
    ).toBeVisible();

    // Verify table structure and at least one recorded adjustment from test 2
    await expect(
      page.getByRole('columnheader', { name: 'Data / Hora' })
    ).toBeVisible();
    await expect(
      page.getByRole('columnheader', { name: 'Ação', exact: true })
    ).toBeVisible();
    await expect(
      page.getByRole('columnheader', { name: 'Disciplina' })
    ).toBeVisible();
    await expect(
      page.getByRole('columnheader', { name: 'Realocação' })
    ).toBeVisible();

    const rows = page.locator('tbody tr');
    expect(await rows.count()).toBeGreaterThan(0);

    const undoButton = page.getByRole('button', {
      name: 'Desfazer Último Ajuste (LIFO)',
    });
    await expect(undoButton).toBeEnabled();

    const revertPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/degree-plan/history/') &&
        res.url().endsWith('/reversions') &&
        res.request().method() === 'POST'
    );

    await undoButton.click();

    const revertRes = await revertPromise;
    expect(revertRes.status()).toBe(200);

    await expect(
      page.getByText('Último ajuste desfeito com sucesso (LIFO).')
    ).toBeVisible();
  });

  test('4. Enforces JWT (401) and PostgreSQL RLS isolation on /degree-plan/summary and /degree-plan/history', async ({
    request,
  }) => {
    const unauthSummary = await request.get(
      `${API_BASE_URL}/degree-plan/summary`
    );
    expect(unauthSummary.status()).toBe(401);

    const unauthHistory = await request.get(
      `${API_BASE_URL}/degree-plan/history`
    );
    expect(unauthHistory.status()).toBe(401);

    const tokenA = await fetchKeycloakAccessToken(
      request,
      STUDENT_A.email,
      STUDENT_A.password
    );
    const tokenB = await fetchKeycloakAccessToken(
      request,
      STUDENT_B.email,
      STUDENT_B.password
    );

    const summaryA = await request.get(`${API_BASE_URL}/degree-plan/summary`, {
      headers: { Authorization: `Bearer ${tokenA}` },
    });
    expect(summaryA.status()).toBe(200);

    const historyB = await request.get(`${API_BASE_URL}/degree-plan/history`, {
      headers: { Authorization: `Bearer ${tokenB}` },
    });
    if (historyB.status() === 200) {
      const itemsB = (await historyB.json()) as unknown[];
      expect(itemsB).toEqual([]);
    } else {
      expect(historyB.status()).toBe(404);
    }
  });
});
