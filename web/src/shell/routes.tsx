import {
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  useRouterState,
} from '@tanstack/react-router';
import { NotebookSheetTemplate } from '@shell/NotebookSheetTemplate';
import type { BreadcrumbItem } from '@shell/GlobalHeader';
import { RemindersBoardPage } from '@modules/review-reminders/ui/pages/RemindersBoardPage';
import { NewReminderPage } from '@modules/review-reminders/ui/pages/NewReminderPage';
import { EditReminderPage } from '@modules/review-reminders/ui/pages/EditReminderPage';
import { NotebookPage } from '@modules/study-notebook/ui/pages/NotebookPage';
import { CurriculumCatalogPage } from '@modules/curriculum-catalog/ui/pages/CurriculumCatalogPage';
import { DegreePlanningPage } from '@modules/degree-planning/ui/pages/DegreePlanningPage';
import { CourseCurationPage } from '@modules/course-curation/ui/pages/CourseCurationPage';

const BREADCRUMB_BY_ROUTE: Record<string, BreadcrumbItem[]> = {
  '/': [{ label: 'Mural de Lembretes' }],
  '/reminders': [{ label: 'Mural de Lembretes' }],
  '/reminders/new': [
    { label: 'Lembretes', to: '/reminders' },
    { label: 'Novo Lembrete' },
  ],
  '/notebook': [{ label: 'Caderno Inteligente' }],
  '/curriculum': [{ label: 'Formação & Catálogo' }],
  '/planning': [{ label: 'Histórico & Integralização' }],
  '/curation': [{ label: 'Nova Matéria & Listas' }],
  '/settings': [{ label: 'Configurações' }],
};

function getBreadcrumb(pathname: string): BreadcrumbItem[] {
  if (BREADCRUMB_BY_ROUTE[pathname]) {
    return BREADCRUMB_BY_ROUTE[pathname];
  }
  if (/^\/reminders\/[^/]+\/edit$/.test(pathname)) {
    return [
      { label: 'Lembretes', to: '/reminders' },
      { label: 'Editar Lembrete' },
    ];
  }
  return [];
}

function RootLayout() {
  const pathname = useRouterState({ select: (s) => s.location.pathname });
  const breadcrumb = getBreadcrumb(pathname);

  return (
    <NotebookSheetTemplate breadcrumb={breadcrumb}>
      <Outlet />
    </NotebookSheetTemplate>
  );
}

const rootRoute = createRootRoute({
  component: RootLayout,
});

const homeRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: RemindersBoardPage,
});

const remindersRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/reminders',
  component: RemindersBoardPage,
});

const newReminderRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/reminders/new',
  component: NewReminderPage,
});

const editReminderRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/reminders/$id/edit',
  component: EditReminderPage,
});

const notebookRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/notebook',
  component: NotebookPage,
});

const curriculumRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/curriculum',
  component: CurriculumCatalogPage,
});

const planningRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/planning',
  component: DegreePlanningPage,
});

const curationRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/curation',
  component: CourseCurationPage,
});

const settingsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/settings',
  component: () => (
    <section className="space-y-2">
      <h1 className="text-2xl font-bold text-notebook-ink">Configurações</h1>
      <p className="text-sm text-notebook-graphite">
        Preferências de conta, S Pen e integração com o Keycloak.
      </p>
    </section>
  ),
});

const routeTree = rootRoute.addChildren([
  homeRoute,
  remindersRoute,
  newReminderRoute,
  editReminderRoute,
  notebookRoute,
  curriculumRoute,
  planningRoute,
  curationRoute,
  settingsRoute,
]);

export const router = createRouter({ routeTree });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
