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

interface NotebookPageResponseDTO {
  id: string;
  courseCode: string;
  conceptTitle: string;
  sceneJson: string;
  latexBlocksJson?: string;
  latexBlocks?: string[];
  videoUrl?: string | null;
  videoTimestampSeconds: number;
}

interface IndexedVideoResponseDTO {
  id: string;
  courseCode: string;
  conceptTitle: string;
  videoUrl: string;
  videoTitle: string;
  timestampSeconds: number;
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
  const listVideosPromise = page.waitForResponse(
    (res) =>
      res.url().includes('/api/v1/videos/index') &&
      res.request().method() === 'GET' &&
      res.status() === 200
  );

  await page.goto('/notebook');
  await page.waitForURL(/\/notebook(?:\?.*)?$/);

  const [listPagesResponse, listVideosResponse] = await Promise.all([
    listPagesPromise,
    listVideosPromise,
  ]);
  expect(listPagesResponse.status()).toBe(200);
  expect(listPagesResponse.request().headers()['authorization']).toMatch(
    /^Bearer\s+\S+\.\S+\.\S+$/
  );
  expect(listVideosResponse.status()).toBe(200);
  expect(listVideosResponse.request().headers()['authorization']).toMatch(
    /^Bearer\s+\S+\.\S+\.\S+$/
  );
}

test.describe('Slice 7 — Study Notebook Workspace (Real Keycloak + API + PostgreSQL)', () => {
  test('1. renders /notebook with course tabs, concept index, study cycle tabs, and Excalidraw canvas', async ({
    page,
  }) => {
    await loginAndOpenNotebook(page);

    // Course tabs at the top
    const courseTablist = page.getByRole('tablist', {
      name: 'Matérias do Caderno',
    });
    await expect(courseTablist).toBeVisible();
    for (const courseCode of ['FVV', 'GA', 'FEMEC', 'AL']) {
      await expect(
        courseTablist.getByRole('tab', { name: courseCode, exact: true })
      ).toBeVisible();
    }
    await expect(
      courseTablist.getByRole('tab', { name: 'FVV', exact: true })
    ).toHaveAttribute('aria-selected', 'true');

    // Concept index sidebar
    const conceptIndex = page.getByRole('complementary', {
      name: 'Índice de Conceitos',
    });
    await expect(conceptIndex).toBeVisible();
    await expect(
      conceptIndex.getByRole('button', {
        name: 'Derivadas Parciais e Gradiente',
      })
    ).toBeVisible();
    await expect(
      conceptIndex.getByRole('button', {
        name: 'Plano Tangente e Diferenciabilidade',
      })
    ).toBeVisible();

    // Switching course tab updates the concept index
    const gaPagesPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/notebook/pages') &&
        res.url().includes('courseCode=GA') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );
    await courseTablist.getByRole('tab', { name: 'GA', exact: true }).click();
    await gaPagesPromise;

    await expect(
      conceptIndex.getByRole('button', {
        name: 'Produto Escalar e Projeção Ortogonal',
      })
    ).toBeVisible();

    // Switch back to FVV
    await courseTablist.getByRole('tab', { name: 'FVV', exact: true }).click();

    // S Pen toolbar & Excalidraw canvas
    const spenToolbar = page.getByRole('toolbar', {
      name: 'Ferramentas da S Pen',
    });
    await expect(spenToolbar).toBeVisible();
    await expect(
      spenToolbar.getByRole('button', { name: 'Caneta' })
    ).toBeVisible();
    await expect(
      spenToolbar.getByRole('button', { name: 'Marca-texto' })
    ).toBeVisible();
    await expect(
      spenToolbar.getByRole('button', { name: 'LaTeX' })
    ).toBeVisible();

    await expect(page.locator('.excalidraw')).toBeVisible();
  });

  test('2. opens LatexEditorModal, inserts a math formula, and displays it on the notebook sheet', async ({
    page,
  }) => {
    await loginAndOpenNotebook(page);

    const spenToolbar = page.getByRole('toolbar', {
      name: 'Ferramentas da S Pen',
    });
    await spenToolbar.getByRole('button', { name: 'LaTeX' }).click();

    const dialog = page.getByRole('dialog', { name: 'Editor LaTeX' });
    await expect(dialog).toBeVisible();

    const formulaInput = dialog.getByLabel('Fórmula LaTeX');
    const customFormula = '\\frac{\\partial f}{\\partial x} = 2xy + 3';
    await formulaInput.fill(customFormula);

    // Live preview inside modal
    await expect(dialog.locator('p', { hasText: customFormula })).toBeVisible();

    await dialog.getByRole('button', { name: 'Inserir na folha' }).click();
    await expect(dialog).toHaveCount(0);

    // Formula rendered in "Blocos LaTeX na Folha"
    await expect(
      page.getByRole('heading', { name: 'Blocos LaTeX na Folha' })
    ).toBeVisible();
    await expect(page.locator('code', { hasText: customFormula })).toBeVisible();
  });

  test('3. configures video lesson URL + timestamp (mm:ss), saves via real POST/PUT /api/v1/notebook/pages, and persists after reload', async ({
    page,
  }) => {
    await loginAndOpenNotebook(page);

    const videoPanel = page.getByRole('complementary', {
      name: 'Painel de Videoaula',
    });
    await expect(videoPanel).toBeVisible();

    const uniqueSuffix = Date.now();
    const targetVideoUrl = `https://www.youtube.com/watch?v=fvv-gradiente-${uniqueSuffix}`;
    const targetTimestamp = '21:35';
    const expectedSeconds = 21 * 60 + 35;
    const targetFormula = `\\nabla f(x,y) = (2xy, x^2+${uniqueSuffix % 100})`;

    // Insert a LaTeX block so both LaTeX and video metadata are persisted together
    await page.getByRole('button', { name: 'Adicionar fórmula' }).click();
    const dialog = page.getByRole('dialog', { name: 'Editor LaTeX' });
    await expect(dialog).toBeVisible();
    await dialog.getByLabel('Fórmula LaTeX').fill(targetFormula);
    await dialog.getByRole('button', { name: 'Inserir na folha' }).click();
    await expect(dialog).toHaveCount(0);

    // Fill video URL and timestamp (mm:ss)
    const videoUrlInput = videoPanel.getByLabel('URL da videoaula');
    await videoUrlInput.fill(targetVideoUrl);

    const timestampInput = videoPanel.getByLabel('Minuto marcado (mm:ss)');
    await timestampInput.fill(targetTimestamp);
    await timestampInput.blur();

    await expect(
      videoPanel.getByText(`Reproduzindo a partir de ${targetTimestamp}`)
    ).toBeVisible();

    // Save sheet via real POST or PUT to /api/v1/notebook/pages
    const saveResponsePromise = page.waitForResponse(
      (res) =>
        (res.url() === `${API_BASE_URL}/notebook/pages` ||
          res.url().startsWith(`${API_BASE_URL}/notebook/pages/`)) &&
        (res.request().method() === 'POST' || res.request().method() === 'PUT')
    );

    await page.getByRole('button', { name: 'Salvar Folha' }).click();

    const saveResponse = await saveResponsePromise;
    expect([200, 201]).toContain(saveResponse.status());
    const saved = (await saveResponse.json()) as NotebookPageResponseDTO;
    expect(saved.id).toBeTruthy();
    expect(saved.courseCode).toBe('FVV');
    expect(saved.videoUrl).toBe(targetVideoUrl);
    expect(saved.videoTimestampSeconds).toBe(expectedSeconds);

    await expect(
      page.getByRole('status').filter({
        hasText: 'Folha salva no caderno com sucesso.',
      })
    ).toBeVisible();

    // Reload page and verify real persistence from PostgreSQL
    const reloadPagesPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/notebook/pages') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.reload();
    await reloadPagesPromise;

    const reloadedVideoPanel = page.getByRole('complementary', {
      name: 'Painel de Videoaula',
    });
    await expect(reloadedVideoPanel).toBeVisible();
    await expect(reloadedVideoPanel.getByLabel('URL da videoaula')).toHaveValue(
      targetVideoUrl
    );
    await expect(
      reloadedVideoPanel.getByLabel('Minuto marcado (mm:ss)')
    ).toHaveValue(targetTimestamp);
    await expect(
      reloadedVideoPanel.getByText(`Reproduzindo a partir de ${targetTimestamp}`)
    ).toBeVisible();
    await expect(
      page.locator('code', { hasText: targetFormula })
    ).toBeVisible();
  });

  test('4. indexes a video bookmark via real POST /api/v1/videos/index (VideoIndexing.Service) and persists after reload', async ({
    page,
  }) => {
    // loginAndOpenNotebook asserts GET /api/v1/videos/index returns 200 with Bearer token
    await loginAndOpenNotebook(page);

    const videoPanel = page.getByRole('complementary', {
      name: 'Painel de Videoaula',
    });
    await expect(videoPanel).toBeVisible();

    const uniqueSuffix = Date.now();
    const targetVideoTitle = `Aula Gradiente FVV ${uniqueSuffix}`;
    const targetVideoUrl = `https://www.youtube.com/watch?v=fvv-index-${uniqueSuffix}`;
    const targetTimestamp = '18:45';
    const expectedSeconds = 18 * 60 + 45;

    await page.locator('#notebook-video-title').fill(targetVideoTitle);
    await page.locator('#notebook-video-url').fill(targetVideoUrl);

    const timestampInput = page.locator('#notebook-video-timestamp');
    await timestampInput.fill(targetTimestamp);
    await timestampInput.blur();

    const createVideoPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/videos/index') &&
        res.request().method() === 'POST'
    );

    await videoPanel
      .getByRole('button', { name: '+ Salvar marcador no minuto' })
      .click();

    const createVideoResponse = await createVideoPromise;
    expect(createVideoResponse.status()).toBe(201);
    expect(createVideoResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const createdMarker =
      (await createVideoResponse.json()) as IndexedVideoResponseDTO;
    expect(createdMarker.id).toBeTruthy();
    expect(createdMarker.courseCode).toBe('FVV');
    expect(createdMarker.videoTitle).toBe(targetVideoTitle);
    expect(createdMarker.videoUrl).toBe(targetVideoUrl);
    expect(createdMarker.timestampSeconds).toBe(expectedSeconds);

    await expect(
      videoPanel.getByRole('status').filter({
        hasText: `Marcador salvo em ${targetTimestamp}.`,
      })
    ).toBeVisible();
    await expect(videoPanel.getByText(targetVideoTitle)).toBeVisible();

    // Reload page and confirm persistence from PostgreSQL via VideoIndexing.Service
    const reloadVideosPromise = page.waitForResponse(
      (res) =>
        res.url().includes('/api/v1/videos/index') &&
        res.request().method() === 'GET' &&
        res.status() === 200
    );

    await page.reload();

    const reloadVideosResponse = await reloadVideosPromise;
    expect(reloadVideosResponse.status()).toBe(200);
    expect(reloadVideosResponse.request().headers()['authorization']).toMatch(
      /^Bearer\s+\S+\.\S+\.\S+$/
    );

    const reloadedVideoPanel = page.getByRole('complementary', {
      name: 'Painel de Videoaula',
    });
    await expect(reloadedVideoPanel).toBeVisible();
    await expect(reloadedVideoPanel.getByText(targetVideoTitle)).toBeVisible();
  });
});
