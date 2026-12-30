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

test.describe('Degree Planning — Onboarding & Home (Real Keycloak + API + PostgreSQL RLS)', () => {
  test('1. Redirects to /onboarding when student has no degree plan (404) and displays OIDC profile, BI, selects, and LGPD notice', async ({
    page,
  }) => {
    const planResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan` &&
        res.request().method() === 'GET'
    );

    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);

    const planResponse = await planResponsePromise;
    expect(planResponse.status()).toBe(404);
    expect(planResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    await page.waitForURL(/\/onboarding$/, { timeout: 20000 });

    await expect(page.getByText(STUDENT_A.name)).toBeVisible();
    await expect(page.getByText(STUDENT_A.email)).toBeVisible();
    await expect(
      page.getByRole('button', { name: /BC&T/ })
    ).toBeVisible();
    await expect(
      page.getByRole('button', { name: /BC&H/ })
    ).toBeVisible();
    await expect(page.locator('#specific-degree')).toBeVisible();
    await expect(page.locator('#current-quarter')).toBeVisible();
    await expect(page.getByText(/Privacidade \(LGPD\)/)).toBeVisible();
  });

  test('2. Manual onboarding creates degree plan (201 Created) and renders 03b. Home — Empty State', async ({
    page,
  }) => {
    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
    await page.waitForURL(/\/onboarding$/, { timeout: 20000 });

    await page.getByRole('button', { name: /BC&T/ }).click();
    await page.locator('#specific-degree').selectOption('Engenharia Aeroespacial');
    await page.locator('#current-quarter').selectOption('2026.2');

    const createPlanPromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/degree-plan` &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: 'Selecionar disciplinas manualmente' })
      .click();

    const createPlanRes = await createPlanPromise;
    expect(createPlanRes.status()).toBe(201);

    await page.waitForURL(/\/$/, { timeout: 20000 });
    await expect(
      page.getByRole('heading', {
        name: 'Seu caderno de 2026.2 ainda está em branco',
      })
    ).toBeVisible();
  });

  test('3. SIGAA transcript upload imports plan (201 Created), strips PII, and renders 03. Home — Quarter Notebooks', async ({
    page,
  }) => {
    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
    await page.waitForURL(/\/$/, { timeout: 20000 });

    await page.goto('/onboarding');
    await page.waitForURL(/\/onboarding$/);

    const sigaaContent = [
      'UNIVERSIDADE FEDERAL DO ABC - HISTORICO ESCOLAR',
      'RG: 123456',
      'CPF: 123.456.789-00',
      '2023.2 OBR BCS0001-15 BASE EXPERIMENTAL APR',
      '2023.3 OBR BCN0402-15 FUNCOES DE UMA VARIAVEL APR',
    ].join('\n');

    await page.locator('#sigaa-file').setInputFiles({
      name: 'sigaa-sample.txt',
      mimeType: 'text/plain',
      buffer: Buffer.from(sigaaContent, 'utf-8'),
    });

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

    const rawJson = await importRes.text();
    expect(rawJson).not.toContain('123456');
    expect(rawJson).not.toContain('123.456.789-00');

    await page.waitForURL(/\/$/, { timeout: 20000 });
    await expect(
      page.getByRole('heading', { name: 'Cadernos de 2026.2' })
    ).toBeVisible();
    expect(await page.locator('article').count()).toBeGreaterThan(0);
  });

  test('4. Enforces JWT (401) and real PostgreSQL RLS isolation between student.a and student.b', async ({
    request,
  }) => {
    const unauthRes = await request.get(`${API_BASE_URL}/degree-plan`);
    expect(unauthRes.status()).toBe(401);

    const tokenB = await fetchKeycloakAccessToken(
      request,
      STUDENT_B.email,
      STUDENT_B.password
    );
    const getByB = await request.get(`${API_BASE_URL}/degree-plan`, {
      headers: { Authorization: `Bearer ${tokenB}` },
    });
    expect(getByB.status()).toBe(404);

    const tokenA = await fetchKeycloakAccessToken(
      request,
      STUDENT_A.email,
      STUDENT_A.password
    );
    const getByA = await request.get(`${API_BASE_URL}/degree-plan`, {
      headers: { Authorization: `Bearer ${tokenA}` },
    });
    expect(getByA.status()).toBe(200);
  });

  test('5. Real 3-page UFABC SIGAA PDF strips LGPD PII, ignores ENADE, marks all 10 APR as COMPLETED, and shows failed/pending courses on Home', async ({
    page,
  }) => {
    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
    await page.waitForURL(/\/$/, { timeout: 20000 });

    await page.goto('/onboarding');
    await page.waitForURL(/\/onboarding$/);

    const fixturePath = path.join(
      __dirname,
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

    const rawJson = await importRes.text();
    // 1. LGPD PII must not leak in the response
    expect(rawJson).not.toContain('520120991');
    expect(rawJson).not.toContain('453.258.978-96');
    expect(rawJson).not.toContain('11202321149');

    const plan = JSON.parse(rawJson) as {
      currentQuarter: string;
      courses: Array<{
        courseCode: string;
        courseName: string;
        quarter: string;
        status: string;
      }>;
    };

    // 2. ENADE must not appear in the degree plan courses
    expect(
      plan.courses.some(
        (c) =>
          c.courseCode.toUpperCase().includes('ENADE') ||
          c.courseName.toUpperCase().includes('ENADE')
      )
    ).toBe(false);

    // 3. All 10 APR courses from the real PDF are marked COMPLETED and NOT PLANNED in the current quarter
    const expectedAprCodes = [
      'BCS0001-15',
      'BIK0102-15',
      'BIS0005-15',
      'BCJ0204-15',
      'BCM0504-15',
      'BCN0402-15',
      'BCJ0205-15',
      'BCL0307-15',
      'BCM0505-22',
      'BIL0304-15',
    ];
    for (const aprCode of expectedAprCodes) {
      const aprEntries = plan.courses.filter((c) => c.courseCode === aprCode);
      expect(aprEntries.some((c) => c.status === 'COMPLETED')).toBe(true);
      expect(
        aprEntries.some(
          (c) => c.quarter === plan.currentQuarter && c.status === 'PLANNED'
        )
      ).toBe(false);
    }

    // 4. Historical courses (COMPLETED/FAILED/CANCELLED) must NEVER be assigned to currentQuarter
    expect(
      plan.courses.some(
        (c) => c.quarter === plan.currentQuarter && c.status !== 'PLANNED'
      )
    ).toBe(false);

    // 5. Only PLANNED (Em andamento) courses for 2026.2 appear on Home (Cadernos de 2026.2)
    await page.waitForURL(/\/$/, { timeout: 20000 });
    await expect(
      page.getByRole('heading', { name: 'Cadernos de 2026.2' })
    ).toBeVisible();
    await expect(
      page.locator('article').filter({ hasText: 'BCN0407-15' }).first()
    ).toBeVisible();
    await expect(
      page.locator('article').filter({ hasText: 'BCN0404-15' }).first()
    ).toBeVisible();
    await expect(
      page.locator('article').filter({ hasText: 'Aprovada' })
    ).toHaveCount(0);
    await expect(
      page.locator('article').filter({ hasText: 'Reprovada' })
    ).toHaveCount(0);
  });
});
