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

const STUDENT_B = {
  email: 'student.b@ufabc.edu.br',
  password: 'PublicaPlus123!',
};

interface FeynmanSessionResponseDTO {
  id: string;
  courseCode: string;
  conceptTitle: string;
  studentExplanation?: string;
  explanation?: string;
  clarityScore?: number | null;
  masteryLevel?: string | null;
  feedbackSummary?: string | null;
  diagnosticFeedback?: string | null;
  guidingQuestion?: string | null;
  socraticQuestion?: string | null;
  createdAt?: string;
  updatedAt?: string | null;
}

async function loginAndOpenFeynman(
  page: Page,
  credentials: { email: string; password: string }
): Promise<string> {
  await page.goto('/login');
  await page
    .getByRole('button', { name: 'Entrar com conta institucional (Keycloak)' })
    .click();

  await page.waitForURL(
    new RegExp(
      `^${OIDC_AUTHORITY.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}/protocol/openid-connect/auth`
    )
  );

  await page.locator('#username').fill(credentials.email);
  await page.locator('#password').fill(credentials.password);
  await page.locator('#kc-login').click();

  await page.waitForURL(
    /\/(?:reminders|home|notebook|feynman|onboarding)?(?:\?.*)?$/,
    {
      timeout: 20000,
    }
  );

  const listSessionsPromise = page.waitForResponse(
    (res) =>
      res.url().includes('/api/v1/feynman/sessions') &&
      res.request().method() === 'GET' &&
      res.status() === 200
  );

  await page.goto('/feynman');
  await page.waitForURL(/\/feynman(?:\?.*)?$/);

  const listSessionsResponse = await listSessionsPromise;
  expect(listSessionsResponse.status()).toBe(200);

  const authHeader = listSessionsResponse.request().headers()['authorization'];
  expect(authHeader).toMatch(/^Bearer\s+\S+\.\S+\.\S+$/);

  return authHeader;
}

test.describe('Slice 9 — Active Validation / Feynman Method (Real Keycloak + API + PostgreSQL)', () => {
  test('1. submits a Feynman explanation, evaluates score/mastery/feedback/guiding question, and persists after reload', async ({
    page,
  }) => {
    await loginAndOpenFeynman(page, STUDENT_A);

    await expect(
      page.getByRole('heading', { name: 'Validação Ativa — Método Feynman' })
    ).toBeVisible();

    const uniqueSuffix = Date.now();
    const conceptTitle = `Gradiente e Derivada Direcional E2E ${uniqueSuffix}`;
    const detailedExplanation =
      'O gradiente de uma função escalar diferenciável é o vetor formado pelas derivadas parciais em cada coordenada. ' +
      'Ele aponta exatamente para a direção de maior taxa de crescimento da função em um ponto, e sua norma indica o valor dessa taxa máxima. ' +
      'Por exemplo, se imaginarmos uma montanha descrita por f(x, y), o gradiente indica para onde subir mais rápido, enquanto a derivada direcional projeta esse gradiente na direção unitária escolhida.';

    await page.locator('#feynman-course').selectOption('FVV');
    await page.locator('#feynman-concept').fill(conceptTitle);
    await page.locator('#feynman-explanation').fill(detailedExplanation);

    const createResponsePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/feynman/sessions` &&
        res.request().method() === 'POST'
    );

    const evaluateResponsePromise = page.waitForResponse(
      (res) =>
        res.url().startsWith(`${API_BASE_URL}/feynman/sessions/`) &&
        res.url().endsWith('/evaluations') &&
        res.request().method() === 'POST'
    );

    await page.getByRole('button', { name: 'Enviar para Avaliação' }).click();

    const createResponse = await createResponsePromise;
    expect(createResponse.status()).toBe(201);
    const created = (await createResponse.json()) as FeynmanSessionResponseDTO;
    expect(created.id).toBeTruthy();
    expect(created.courseCode).toBe('FVV');
    expect(created.conceptTitle).toBe(conceptTitle);

    const evaluateResponse = await evaluateResponsePromise;
    expect(evaluateResponse.status()).toBe(200);
    expect(evaluateResponse.url()).toContain(
      `/api/v1/feynman/sessions/${encodeURIComponent(created.id)}/evaluations`
    );

    const evaluated =
      (await evaluateResponse.json()) as FeynmanSessionResponseDTO;
    const score = Number(evaluated.clarityScore);
    expect(Number.isFinite(score)).toBe(true);
    expect(score).toBeGreaterThanOrEqual(0);
    expect(score).toBeLessThanOrEqual(100);

    const feedbackText =
      evaluated.feedbackSummary ?? evaluated.diagnosticFeedback ?? '';
    expect(feedbackText.trim().length).toBeGreaterThan(0);

    const guidingQuestionText =
      evaluated.guidingQuestion ?? evaluated.socraticQuestion ?? '';
    expect(guidingQuestionText.trim().length).toBeGreaterThan(0);

    // Verify evaluation result card in UI
    const resultCard = page.getByRole('article', {
      name: 'Resultado da Avaliação Feynman',
    });
    await expect(resultCard).toBeVisible();
    await expect(resultCard.getByRole('heading', { name: conceptTitle })).toBeVisible();
    await expect(
      resultCard.getByText(String(Math.round(score)), { exact: true })
    ).toBeVisible();
    await expect(
      resultCard.getByText(/^(Dominado|Em Evolução|Revisar)$/)
    ).toBeVisible();

    await expect(
      resultCard.getByRole('heading', { name: 'Feedback Diagnóstico' })
    ).toBeVisible();
    await expect(resultCard.getByText(feedbackText)).toBeVisible();

    await expect(
      resultCard.getByRole('heading', { name: 'Pergunta Socrática Norteadora' })
    ).toBeVisible();
    await expect(resultCard.getByText(guidingQuestionText)).toBeVisible();

    // Reload and verify persistence from PostgreSQL
    const reloadSessionsPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/feynman/sessions') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.reload();
    const reloadSessionsResponse = await reloadSessionsPromise;
    expect(reloadSessionsResponse.status()).toBe(200);

    const historySessionButton = page
      .getByRole('button', {
        name: new RegExp(conceptTitle),
      })
      .first();
    await expect(historySessionButton).toBeVisible();
    await historySessionButton.click();

    const reloadedResultCard = page.getByRole('article', {
      name: 'Resultado da Avaliação Feynman',
    });
    await expect(reloadedResultCard).toBeVisible();
    await expect(
      reloadedResultCard.getByText(String(Math.round(score)))
    ).toBeVisible();
    await expect(
      reloadedResultCard.getByText(/^(Dominado|Em Evolução|Revisar)$/)
    ).toBeVisible();
    await expect(reloadedResultCard.getByText(feedbackText)).toBeVisible();
    await expect(reloadedResultCard.getByText(guidingQuestionText)).toBeVisible();
  });

  test('2. enforces JWT authentication (401 without token) and RLS isolation between student.a and student.b', async ({
    browser,
    request,
  }) => {
    // Unauthenticated requests must be rejected with 401
    const unauthGet = await request.get(`${API_BASE_URL}/feynman/sessions`);
    expect(unauthGet.status()).toBe(401);

    const unauthPost = await request.post(`${API_BASE_URL}/feynman/sessions`, {
      data: {
        courseCode: 'FVV',
        conceptTitle: 'Acesso não autenticado',
        studentExplanation:
          'Esta requisição sem token JWT deve ser bloqueada pela API.',
      },
    });
    expect(unauthPost.status()).toBe(401);

    // Student A logs in and creates a private Feynman session
    const contextA = await browser.newContext();
    const pageA = await contextA.newPage();
    let studentASessionId = '';
    const uniqueConceptA = `Sessão Privada RLS Student A ${Date.now()}`;

    try {
      const tokenHeaderA = await loginAndOpenFeynman(pageA, STUDENT_A);

      const createResA = await request.post(`${API_BASE_URL}/feynman/sessions`, {
        headers: {
          Authorization: tokenHeaderA,
        },
        data: {
          courseCode: 'ALGA',
          conceptTitle: uniqueConceptA,
          studentExplanation:
            'Autovetores são vetores não nulos cuja direção não muda após uma transformação linear, sofrendo apenas escalonamento pelo autovalor correspondente.',
        },
      });
      expect(createResA.status()).toBe(201);
      const createdA = (await createResA.json()) as FeynmanSessionResponseDTO;
      studentASessionId = createdA.id;
      expect(studentASessionId).toBeTruthy();

      const listResA = await request.get(`${API_BASE_URL}/feynman/sessions`, {
        headers: {
          Authorization: tokenHeaderA,
        },
      });
      expect(listResA.status()).toBe(200);
      const sessionsA = (await listResA.json()) as FeynmanSessionResponseDTO[];
      expect(sessionsA.some((s) => s.id === studentASessionId)).toBe(true);
    } finally {
      await contextA.close();
    }

    // Student B logs in on an isolated browser context and must NOT see or mutate Student A's session
    const contextB = await browser.newContext();
    const pageB = await contextB.newPage();

    try {
      const tokenHeaderB = await loginAndOpenFeynman(pageB, STUDENT_B);

      const listResB = await request.get(`${API_BASE_URL}/feynman/sessions`, {
        headers: {
          Authorization: tokenHeaderB,
        },
      });
      expect(listResB.status()).toBe(200);
      const sessionsB = (await listResB.json()) as FeynmanSessionResponseDTO[];
      expect(sessionsB.some((s) => s.id === studentASessionId)).toBe(false);
      expect(
        sessionsB.some((s) => s.conceptTitle === uniqueConceptA)
      ).toBe(false);

      // UI for Student B must also not display Student A's session
      await expect(pageB.getByText(uniqueConceptA)).toHaveCount(0);

      // Cross-tenant evaluate and delete must fail (403 or 404 under RLS)
      const crossEvaluateRes = await request.post(
        `${API_BASE_URL}/feynman/sessions/${encodeURIComponent(studentASessionId)}/evaluations`,
        {
          headers: {
            Authorization: tokenHeaderB,
          },
          data: {
            studentExplanation:
              'Tentativa de avaliar sessão de outro estudante.',
          },
        }
      );
      expect([403, 404]).toContain(crossEvaluateRes.status());

      const crossDeleteRes = await request.delete(
        `${API_BASE_URL}/feynman/sessions/${encodeURIComponent(studentASessionId)}`,
        {
          headers: {
            Authorization: tokenHeaderB,
          },
        }
      );
      expect([403, 404]).toContain(crossDeleteRes.status());
    } finally {
      await contextB.close();
    }
  });
});
