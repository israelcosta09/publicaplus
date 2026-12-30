import { expect, test, type APIRequestContext, type Page } from '@playwright/test';

const RAW_API_BASE_URL =
  process.env.VITE_API_BASE_URL ?? 'http://localhost:5102/api/v1';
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

async function loginAndNavigateToCatalog(page: Page) {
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

  await page.waitForURL(/\/reminders(?:\?.*)?$/, { timeout: 20000 });

  await page.getByRole('button', { name: 'Abrir menu lateral' }).click();
  const drawer = page.getByRole('complementary', {
    name: 'Menu lateral principal',
  });
  await expect(drawer).toBeVisible();

  const catalogResponsePromise = page.waitForResponse(
    (res) =>
      res.url().startsWith(`${API_BASE_URL}/catalog/courses`) &&
      res.request().method() === 'GET' &&
      res.status() === 200
  );

  await drawer.getByRole('link', { name: 'Catálogo UFABC' }).click();
  await page.waitForURL(/\/catalog(?:\?.*)?$/);

  const catalogResponse = await catalogResponsePromise;
  expect(catalogResponse.status()).toBe(200);
  expect(catalogResponse.request().headers()['authorization']).toMatch(
    /^Bearer\s+\S+\.\S+\.\S+$/
  );

  await expect(
    page.getByRole('heading', { name: 'Catálogo UFABC' })
  ).toBeVisible();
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

test.describe('Curriculum Catalog — Real Keycloak + API + PostgreSQL 17', () => {
  test('1. Real OIDC login -> navigate to /catalog via SideMenuDrawer loads real UFABC seed courses with Bearer JWT', async ({
    page,
  }) => {
    await loginAndNavigateToCatalog(page);

    await expect(page.getByText('20 disciplinas encontradas')).toBeVisible();
    await expect(page.getByText('BCN0407-15')).toBeVisible();
    await expect(page.getByText('ESAE001-17')).toBeVisible();
  });

  test('2. Search by code/name (BCN0407-15 / FVV) filters via real API and displays T-P-E-I (4-0-0-4) and 4 CP', async ({
    page,
  }) => {
    await loginAndNavigateToCatalog(page);

    const searchInput = page.getByPlaceholder(/Buscar por código ou nome/i);
    const searchResponsePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/catalog/courses') &&
        res.url().includes('search=BCN0407-15') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await searchInput.fill('BCN0407-15');
    await searchResponsePromise;

    await expect(page.getByText('1 disciplina encontrada')).toBeVisible();
    await expect(page.getByText('BCN0407-15')).toBeVisible();
    await expect(
      page.getByText(/Fun[cç][oõ]es de V[aá]rias Vari[aá]veis/i)
    ).toBeVisible();
    await expect(page.getByText('T-P-E-I: 4-0-0-4')).toBeVisible();
    await expect(page.getByText('4 CP')).toBeVisible();
  });

  test('3. Filter by category (Obrigatória Aero) and offered quarter, then reset to Todos/Todas', async ({
    page,
  }) => {
    await loginAndNavigateToCatalog(page);

    const categorySelect = page.getByLabel('Filtrar por categoria');

    const aeroResponsePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/catalog/courses') &&
        res.url().includes('category=MANDATORY_AERO') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );
    await categorySelect.selectOption('MANDATORY_AERO');
    await aeroResponsePromise;

    await expect(page.getByText('ESAE001-17')).toBeVisible();
    await expect(page.getByText('ESAE005-23')).toBeVisible();

    const q2ResponsePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/catalog/courses') &&
        res.url().includes('category=MANDATORY_AERO') &&
        res.url().includes('offeredInQuarter=2') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );
    await page.getByRole('button', { name: '2º Quad (.2)' }).click();
    await q2ResponsePromise;

    await expect(page.getByText('ESAE005-23')).toBeVisible();
    await expect(page.getByText('ESAE001-17')).toHaveCount(0);

    await page.getByRole('button', { name: 'Todos' }).click();
    await categorySelect.selectOption('');

    await expect(page.getByText('20 disciplinas encontradas')).toBeVisible();
  });

  test('4. Course details modal shows official syllabus and course classifications for BCN0407-15 and closes cleanly', async ({
    page,
  }) => {
    await loginAndNavigateToCatalog(page);

    const searchInput = page.getByPlaceholder(/Buscar por código ou nome/i);
    await searchInput.fill('BCN0407-15');
    await expect(page.getByText('1 disciplina encontrada')).toBeVisible();

    await page
      .getByRole('button', { name: /BCN0407-15/i })
      .click();

    const dialog = page.getByRole('dialog');
    await expect(dialog).toBeVisible();
    await expect(
      dialog.getByRole('heading', {
        name: /Fun[cç][oõ]es de V[aá]rias Vari[aá]veis/i,
      })
    ).toBeVisible();
    await expect(dialog.getByText('4-0-0-4')).toBeVisible();
    await expect(dialog.getByText('4 créditos')).toBeVisible();
    await expect(dialog.getByText('Ementa', { exact: true })).toBeVisible();
    await expect(
      dialog.getByText(/derivadas parciais, gradiente e diferenciabilidade/i)
    ).toBeVisible();
    await expect(
      dialog.getByText('Classificações por Curso', { exact: true })
    ).toBeVisible();
    await expect(dialog.getByText('BC&T Mandatory')).toBeVisible();

    await dialog
      .getByRole('button', { name: 'Fechar detalhes da disciplina' })
      .click();
    await expect(dialog).toHaveCount(0);
  });

  test('5. Security & 404: unauthenticated GET /catalog/courses -> 401; real Keycloak JWT GET /catalog/courses/INVALID-99 -> 404', async ({
    request,
  }) => {
    const unauthRes = await request.get(`${API_BASE_URL}/catalog/courses`);
    expect(unauthRes.status()).toBe(401);

    const token = await fetchKeycloakAccessToken(
      request,
      STUDENT_A.email,
      STUDENT_A.password
    );

    const notFoundRes = await request.get(
      `${API_BASE_URL}/catalog/courses/INVALID-99`,
      {
        headers: { Authorization: `Bearer ${token}` },
      }
    );
    expect(notFoundRes.status()).toBe(404);
  });
});
