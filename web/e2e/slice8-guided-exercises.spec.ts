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

interface GuidedExerciseResponseDTO {
  id: string;
  courseCode: string;
  conceptTitle: string;
  prompt: string;
  studentAnswerText?: string | null;
  masteryStatus?: string;
  status?: string;
  diagnosticFeedback?: unknown;
  diagnosticFeedbackJson?: string | null;
}

async function loginAndOpenNotebook(page: Page): Promise<void> {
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

  await page.waitForURL(/\/(?:reminders|home|notebook|onboarding)?(?:\?.*)?$/, {
    timeout: 20000,
  });

  const listPagesPromise = page.waitForResponse(
    (res) =>
      res.url().includes('/api/v1/notebook/pages') &&
      res.request().method() === 'GET' &&
      res.status() === 200
  );

  await page.goto('/notebook');
  await page.waitForURL(/\/notebook(?:\?.*)?$/);

  const listPagesResponse = await listPagesPromise;
  expect(listPagesResponse.status()).toBe(200);
  expect(listPagesResponse.request().headers()['authorization']).toMatch(
    /^Bearer\s+\S+\.\S+\.\S+$/
  );
}

test.describe('Slice 8 — Guided Exercises & OCR Diagnostic Correction (Real Keycloak + API + PostgreSQL)', () => {
  test('1. opens tab 2. Lista Guiada & OCR, creates a guided exercise, submits a step-by-step resolution, and displays pt-BR diagnostic feedback with updated status', async ({
    page,
  }) => {
    await loginAndOpenNotebook(page);

    // Switch to tab "2. Lista Guiada & OCR" and wait for real GET /api/v1/notebook/exercises
    const listExercisesPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/notebook/exercises') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    const cycleTablist = page.getByRole('tablist', {
      name: 'Ciclo de Estudos',
    });
    const guidedTab = cycleTablist.getByRole('tab', {
      name: '2. Lista Guiada & OCR',
    });
    await guidedTab.click();
    await expect(guidedTab).toHaveAttribute('aria-selected', 'true');

    const listExercisesResponse = await listExercisesPromise;
    expect(listExercisesResponse.status()).toBe(200);

    await expect(
      page.getByRole('heading', {
        name: 'Lista Guiada & Correção Diagnóstica OCR',
      })
    ).toBeVisible();

    // Create a real guided exercise via POST /api/v1/notebook/exercises -> 201
    const uniqueSuffix = Date.now();
    const exercisePrompt = `Calcule o vetor gradiente de f(x, y) = x^2*y + 3*y^2 no ponto (1, 2) [E2E-${uniqueSuffix}]`;

    await page.getByLabel('Enunciado do exercício guiado').fill(exercisePrompt);

    const createExercisePromise = page.waitForResponse(
      (res) =>
        res.url() === `${API_BASE_URL}/notebook/exercises` &&
        res.request().method() === 'POST'
    );

    await page.getByRole('button', { name: 'Adicionar exercício' }).click();

    const createExerciseResponse = await createExercisePromise;
    expect(createExerciseResponse.status()).toBe(201);
    const created =
      (await createExerciseResponse.json()) as GuidedExerciseResponseDTO;
    expect(created.id).toBeTruthy();
    expect(created.courseCode).toBe('FVV');
    expect(created.prompt).toBe(exercisePrompt);

    await expect(
      page.getByRole('status').filter({
        hasText: 'Exercício adicionado à lista guiada.',
      })
    ).toBeVisible();
    await expect(page.getByText(exercisePrompt).first()).toBeVisible();

    // Submit a real step-by-step resolution via POST /api/v1/notebook/exercises/{id}/diagnostics -> 200
    const stepByStepResolution = [
      'Passo 1: Calcular a derivada parcial em relação a x mantendo y constante: df/dx = 2xy.',
      'Passo 2: Calcular a derivada parcial em relação a y mantendo x constante: df/dy = x^2 + 6y.',
      'Passo 3: Avaliar no ponto (1, 2): df/dx(1, 2) = 2(1)(2) = 4 e df/dy(1, 2) = 1^2 + 6(2) = 13.',
      'Conclusão: O vetor gradiente no ponto (1, 2) é ∇f(1, 2) = (4, 13).',
    ].join('\n');

    await page
      .getByLabel('Resolução por escrito (opcional se enviar foto manuscrita)')
      .fill(stepByStepResolution);

    const diagnosePromise = page.waitForResponse(
      (res) =>
        res.url() ===
          `${API_BASE_URL}/notebook/exercises/${encodeURIComponent(created.id)}/diagnostics` &&
        res.request().method() === 'POST'
    );

    await page
      .getByRole('button', { name: 'Enviar para Correção Diagnóstica OCR' })
      .click();

    const diagnoseResponse = await diagnosePromise;
    expect(diagnoseResponse.status()).toBe(200);
    const diagnosed =
      (await diagnoseResponse.json()) as GuidedExerciseResponseDTO;
    expect(diagnosed.id).toBe(created.id);

    const rawStatus = String(
      diagnosed.masteryStatus ?? diagnosed.status ?? ''
    ).toUpperCase();
    expect(['PARTIAL', 'MASTERED', 'PARCIAL', 'DOMINADO']).toContain(rawStatus);

    await expect(
      page.getByRole('status').filter({
        hasText: 'Correção diagnóstica OCR concluída com sucesso.',
      })
    ).toBeVisible();

    // Verify diagnostic feedback panel in pt-BR and updated status badge ("Parcial" or "Dominado")
    const feedbackHeading = page.getByRole('heading', {
      name: 'Feedback Diagnóstico',
    });
    await expect(feedbackHeading).toBeVisible();

    const feedbackCard = feedbackHeading.locator('..').locator('..').locator('..');
    await expect(feedbackCard.getByText(/Parcial|Dominado/)).toBeVisible();

    const summaryText = await feedbackCard.locator('p').first().innerText();
    expect(summaryText.trim().length).toBeGreaterThan(10);
  });

  test('2. enforces JWT isolation (401 without token) on /api/v1/notebook/exercises', async ({
    request,
  }) => {
    const unauthenticatedGet = await request.get(
      `${API_BASE_URL}/notebook/exercises?courseCode=FVV`
    );
    expect(unauthenticatedGet.status()).toBe(401);

    const unauthenticatedPost = await request.post(
      `${API_BASE_URL}/notebook/exercises`,
      {
        data: {
          courseCode: 'FVV',
          conceptTitle: 'Derivadas Parciais e Gradiente',
          prompt: 'Tentativa sem token JWT',
        },
      }
    );
    expect(unauthenticatedPost.status()).toBe(401);
  });
});
