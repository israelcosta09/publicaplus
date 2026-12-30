import { expect, test, type APIRequestContext, type Page } from '@playwright/test';

const RAW_API_BASE_URL =
  process.env.VITE_API_BASE_URL ?? 'http://localhost:5101';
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

  await page.waitForURL(new RegExp(`^${OIDC_AUTHORITY.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}/protocol/openid-connect/auth`));

  await page.locator('#username').fill(email);
  await page.locator('#password').fill(password);

  const remindersResponsePromise = page.waitForResponse(
    (res) =>
      res.url().startsWith(`${API_BASE_URL}/reminders`) &&
      res.request().method() === 'GET' &&
      res.status() === 200
  );

  await page.locator('#kc-login').click();

  await page.waitForURL(/\/reminders(?:\?.*)?$/, { timeout: 20000 });
  const remindersResponse = await remindersResponsePromise;
  expect(remindersResponse.status()).toBe(200);
  expect(remindersResponse.request().headers()['authorization']).toMatch(
    /^Bearer\s+\S+\.\S+\.\S+$/
  );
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

test.describe('Identity OIDC PKCE + Real Keycloak + API + PostgreSQL RLS', () => {
  test('1. Route protection redirects unauthenticated access on /reminders and /settings to /login', async ({
    page,
  }) => {
    await page.goto('/reminders');
    await page.waitForURL(/\/login$/);
    await expect(page.getByRole('heading', { name: 'Publica+' })).toBeVisible();

    await page.goto('/settings');
    await page.waitForURL(/\/login$/);
    await expect(page.getByRole('heading', { name: 'Publica+' })).toBeVisible();
  });

  test('2. Login OIDC screen renders Publica+, 3 OIDC buttons with real SVGs, and zero password/email inputs', async ({
    page,
  }) => {
    await page.goto('/login');

    await expect(page.getByRole('heading', { name: 'Publica+' })).toBeVisible();

    const providerLabels = [
      'Continuar com Google',
      'Continuar com Apple',
      'Continuar com Microsoft Entra ID',
    ];

    for (const label of providerLabels) {
      const btn = page.getByRole('button', { name: label });
      await expect(btn).toBeVisible();
      await expect(btn.locator('svg')).toHaveCount(1);
    }

    await expect(page.locator('input[type="password"]')).toHaveCount(0);
    await expect(page.locator('input[type="email"]')).toHaveCount(0);
  });

  test('3. Real OIDC PKCE login via Keycloak redirects through /auth/callback to /reminders with 200 OK', async ({
    page,
  }) => {
    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
    await expect(page).toHaveURL(/\/reminders(?:\?.*)?$/);
  });

  test('4. Settings & Goals (/settings) via SideMenuDrawer shows Ana Silva, UFABC goals, and performs real OIDC logout', async ({
    page,
  }) => {
    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);

    await page
      .getByRole('button', { name: 'Abrir menu lateral' })
      .click();

    const drawer = page.getByRole('complementary', {
      name: 'Menu lateral principal',
    });
    await expect(drawer).toBeVisible();
    await drawer.getByRole('link', { name: 'Configurações e Metas' }).click();

    await page.waitForURL(/\/settings$/);

    await expect(page.getByText(STUDENT_A.name)).toBeVisible();
    await expect(page.getByText(STUDENT_A.email)).toBeVisible();
    await expect(page.getByText(/108 créditos/)).toBeVisible();
    await expect(page.getByText(/202 créditos/)).toBeVisible();
    await expect(page.getByText(/310 créditos/)).toBeVisible();

    await page.getByRole('button', { name: 'Sair da Conta' }).click();
    await page.waitForURL(/\/login$/, { timeout: 20000 });

    await page.goto('/reminders');
    await page.waitForURL(/\/login$/);
  });

  test('5. Enforces JWT (401) and PostgreSQL RLS isolation between real Keycloak JWTs (student.a vs student.b)', async ({
    request,
  }) => {
    // Unauthenticated request -> 401 Unauthorized
    const unauthRes = await request.get(`${API_BASE_URL}/reminders`);
    expect(unauthRes.status()).toBe(401);

    // Acquire real JWTs from Keycloak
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

    // Create reminder as student.a -> 201 Created
    const createRes = await request.post(`${API_BASE_URL}/reminders`, {
      headers: { Authorization: `Bearer ${tokenA}` },
      data: {
        title: 'Revisão RLS — Mecânica Clássica',
        description: 'Teste E2E de isolamento multi-tenant via PostgreSQL RLS.',
        courseName: 'Mecânica Clássica',
        type: 'REVIEW',
        scheduledFor: new Date(
          Date.now() + 3 * 24 * 60 * 60 * 1000
        ).toISOString(),
      },
    });
    expect(createRes.status()).toBe(201);
    const created = (await createRes.json()) as { id: string };
    expect(created.id).toBeTruthy();

    // student.b cannot read or delete student.a's reminder -> 404 Not Found
    const getByB = await request.get(`${API_BASE_URL}/reminders/${created.id}`, {
      headers: { Authorization: `Bearer ${tokenB}` },
    });
    expect(getByB.status()).toBe(404);

    const deleteByB = await request.delete(
      `${API_BASE_URL}/reminders/${created.id}`,
      {
        headers: { Authorization: `Bearer ${tokenB}` },
      }
    );
    expect(deleteByB.status()).toBe(404);

    // student.a can read (200) and delete (204) their own reminder
    const getByA = await request.get(`${API_BASE_URL}/reminders/${created.id}`, {
      headers: { Authorization: `Bearer ${tokenA}` },
    });
    expect(getByA.status()).toBe(200);

    const deleteByA = await request.delete(
      `${API_BASE_URL}/reminders/${created.id}`,
      {
        headers: { Authorization: `Bearer ${tokenA}` },
      }
    );
    expect(deleteByA.status()).toBe(204);
  });
});
