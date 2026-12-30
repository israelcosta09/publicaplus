import { expect, test, type APIRequestContext, type Page } from '@playwright/test';

interface CuratedConceptDTO {
  id?: string;
  title: string;
  orderIndex: number;
  confirmed: boolean;
}

interface CuratedCourseDTO {
  id: string;
  courseCode: string;
  courseName: string;
  quarter: string;
  syllabusSource: string;
  concepts: CuratedConceptDTO[];
}

const RAW_API_BASE_URL =
  process.env.VITE_API_BASE_URL ?? 'http://localhost:5100/api/v1';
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

const STUDENT_B = {
  email: 'student.b@ufabc.edu.br',
  password: 'PublicaPlus123!',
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

  await page.waitForURL((url) => !url.pathname.startsWith('/login'), {
    timeout: 20000,
  });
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
  return body.access_token as string;
}

async function cleanupCuratedCoursesByCode(
  request: APIRequestContext,
  token: string,
  courseCode: string
): Promise<void> {
  const listRes = await request.get(`${API_BASE_URL}/course-curation/courses`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  if (listRes.status() !== 200) return;

  const courses = (await listRes.json()) as CuratedCourseDTO[];
  for (const course of courses) {
    if (course.courseCode === courseCode && course.id) {
      await request.delete(
        `${API_BASE_URL}/course-curation/courses/${course.id}`,
        {
          headers: { Authorization: `Bearer ${token}` },
        }
      );
    }
  }
}

test.describe('Course Curation & Concept Extraction (Slice 6 — Real API + PostgreSQL)', () => {
  test('1. accesses /curation/new, selects course & quarter, extracts concepts from syllabus text, edits/adds/removes concepts and saves curated course', async ({
    page,
    request,
  }) => {
    const tokenA = await fetchKeycloakAccessToken(
      request,
      STUDENT_A.email,
      STUDENT_A.password
    );
    await cleanupCuratedCoursesByCode(request, tokenA, 'BCN0404-15');

    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);

    await page.goto('/curation/new');
    await expect(page).toHaveURL(/\/curation\/new$/);
    await expect(
      page.getByRole('heading', { name: 'Nova Matéria' })
    ).toBeVisible();

    // 1. Select course by searching code/name and choosing quarter
    const searchInput = page.getByPlaceholder(
      'Buscar por código ou nome da disciplina...'
    );
    await searchInput.fill('Geometria Analítica');

    const courseOption = page.getByRole('option', {
      name: /BCN0404-15 — Geometria Analítica/,
    });
    await expect(courseOption).toBeVisible();
    await courseOption.click();
    await expect(courseOption).toHaveAttribute('aria-selected', 'true');

    await page.getByLabel('Quadrimestre').selectOption('2026.2');
    await expect(page.getByLabel('Quadrimestre')).toHaveValue('2026.2');

    // 2. Select syllabus source (PDF / pasted syllabus text) and extract concepts via real API
    await page
      .getByRole('radio', { name: /Enviar Plano de Ensino em PDF/ })
      .check();

    const syllabusTextarea = page.getByLabel(
      'Ou cole o texto da ementa / tópicos'
    );
    await expect(syllabusTextarea).toBeVisible();
    await syllabusTextarea.fill(
      [
        'Ementa: Geometria Analítica (BCN0404-15)',
        '1. Vetores no R2 e R3, produto escalar e produto vetorial.',
        '2. Equações de retas e planos no espaço tridimensional.',
        '3. Cônicas: elipse, hipérbole e parábola.',
        '4. Superfícies quádricas e coordenadas polares.',
      ].join('\n')
    );

    const extractResponsePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/course-curation/concept-extractions') &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: 'Gerar Conceitos Sugeridos' })
      .click();

    const extractResponse = await extractResponsePromise;
    expect(extractResponse.status()).toBe(200);
    expect(extractResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const firstConceptInput = page.getByLabel('Conceito 1');
    await expect(firstConceptInput).toBeVisible({ timeout: 15000 });

    // 3. Edit first extracted concept, add a custom concept, and remove a concept
    const editedTitle = 'Vetores, Produto Escalar e Vetorial (Revisado)';
    await firstConceptInput.fill(editedTitle);
    await expect(firstConceptInput).toHaveValue(editedTitle);

    const newConceptInput = page.getByPlaceholder(
      'Digite o título de um novo conceito...'
    );
    const addedTitle = 'Transformações Lineares no Plano';
    await newConceptInput.fill(addedTitle);
    await page.getByRole('button', { name: '+ Adicionar conceito' }).click();

    const addedConceptInput = page.locator(
      `input[value="${addedTitle}"]`
    );
    await expect(addedConceptInput).toBeVisible();

    // Remove the second concept if more than 2 exist, otherwise remove the newly added one and re-add
    const secondConceptInput = page.getByLabel('Conceito 2');
    if (await secondConceptInput.isVisible()) {
      const secondTitle = await secondConceptInput.inputValue();
      await page
        .getByRole('button', {
          name: `Excluir conceito ${secondTitle || '2'}`,
        })
        .click();
    }

    // 4. Save curated course via real POST /api/v1/course-curation/courses
    const createResponsePromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/course-curation/courses') &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: /Confirmar e Criar Caderno/ })
      .click();

    const createResponse = await createResponsePromise;
    expect(createResponse.status()).toBe(201);
    expect(createResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const created = (await createResponse.json()) as CuratedCourseDTO;
    expect(created.id).toBeTruthy();
    expect(created.courseCode).toBe('BCN0404-15');
    expect(created.courseName).toBe('Geometria Analítica');
    expect(created.quarter).toBe('2026.2');
    expect(created.concepts.some((c) => c.title === editedTitle)).toBe(true);

    // Redirects to /notebook upon creation
    await expect(page).toHaveURL(/\/notebook(?:\?.*)?$/);

    // Clean up created course in PostgreSQL
    await cleanupCuratedCoursesByCode(request, tokenA, 'BCN0404-15');
  });

  test('2. disables submit button when no concepts exist and enforces RLS isolation between students', async ({
    page,
    request,
  }) => {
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

    await loginViaKeycloak(page, STUDENT_A.email, STUDENT_A.password);
    await page.goto('/curation/new');

    const submitButton = page.getByRole('button', {
      name: /Confirmar e Criar Caderno/,
    });
    await expect(submitButton).toBeDisabled();

    // Create a curated course as Student A directly via real API
    const createRes = await request.post(
      `${API_BASE_URL}/course-curation/courses`,
      {
        headers: { Authorization: `Bearer ${tokenA}` },
        data: {
          courseCode: 'E2E-RLS-01',
          courseName: 'Disciplina Privada Aluno A',
          quarter: '2026.1',
          syllabusSource: 'MANUAL',
          concepts: [
            { title: 'Conceito Privado 1', orderIndex: 1, confirmed: true },
          ],
        },
      }
    );
    expect(createRes.status()).toBe(201);
    const createdA = (await createRes.json()) as CuratedCourseDTO;

    // Student B must NOT see Student A's curated course
    const listBRes = await request.get(
      `${API_BASE_URL}/course-curation/courses`,
      {
        headers: { Authorization: `Bearer ${tokenB}` },
      }
    );
    expect(listBRes.status()).toBe(200);
    const listB = (await listBRes.json()) as CuratedCourseDTO[];
    expect(listB.some((c) => c.id === createdA.id)).toBe(false);

    // Clean up as Student A
    await cleanupCuratedCoursesByCode(request, tokenA, 'E2E-RLS-01');
  });
});
