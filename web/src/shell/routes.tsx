import { useEffect } from 'react';
import {
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  useNavigate,
  useRouterState,
} from '@tanstack/react-router';
import { Loader2 } from 'lucide-react';
import { useAuth } from '@shared/auth/authContext';
import { NotebookSheetTemplate } from '@shell/NotebookSheetTemplate';
import type { BreadcrumbItem } from '@shell/GlobalHeader';
import { LoginPage } from '@modules/identity/ui/pages/LoginPage';
import { AuthCallbackPage } from '@modules/identity/ui/pages/AuthCallbackPage';
import { SettingsPage } from '@modules/identity/ui/pages/SettingsPage';
import { RemindersBoardPage } from '@modules/review-reminders/ui/pages/RemindersBoardPage';
import { NewReminderPage } from '@modules/review-reminders/ui/pages/NewReminderPage';
import { EditReminderPage } from '@modules/review-reminders/ui/pages/EditReminderPage';
import { NotebookPage } from '@modules/study-notebook/ui/pages/NotebookPage';
import { CurriculumCatalogPage } from '@modules/curriculum-catalog/ui/pages/CurriculumCatalogPage';
import { DegreeMatrixPage } from '@modules/degree-planning/ui/pages/DegreeMatrixPage';
import { RecordGradePage } from '@modules/degree-planning/ui/pages/RecordGradePage';
import { AdjustmentHistoryPage } from '@modules/degree-planning/ui/pages/AdjustmentHistoryPage';
import { HomePage } from '@modules/degree-planning/ui/pages/HomePage';
import { OnboardingPage } from '@modules/degree-planning/ui/pages/OnboardingPage';
import { CourseCurationPage } from '@modules/course-curation/ui/pages/CourseCurationPage';
import { NewCoursePage } from '@modules/course-curation/ui/pages/NewCoursePage';
import { FeynmanValidationPage } from '@modules/active-validation/ui/pages/FeynmanValidationPage';
import { MindMapPage } from '@modules/review-reminders/ui/pages/MindMapPage';
import { ExamReviewPage } from '@modules/review-reminders/ui/pages/ExamReviewPage';

const PUBLIC_ROUTES = new Set(['/login', '/auth/callback']);

const BREADCRUMB_BY_ROUTE: Record<string, BreadcrumbItem[]> = {
  '/': [{ label: 'Cadernos do Quadrimestre' }],
  '/onboarding': [{ label: 'Onboarding' }],
  '/reminders': [{ label: 'Mural de Lembretes' }],
  '/reminders/new': [
    { label: 'Lembretes', to: '/reminders' },
    { label: 'Novo Lembrete' },
  ],
  '/notebook': [{ label: 'Caderno Inteligente' }],
  '/catalog': [{ label: 'Catálogo UFABC' }],
  '/curriculum': [{ label: 'Catálogo UFABC' }],
  '/planning': [{ label: 'Histórico & Integralização' }],
  '/planning/grade': [
    { label: 'Histórico & Integralização', to: '/planning' },
    { label: 'Lançar Conceito' },
  ],
  '/planning/history': [
    { label: 'Histórico & Integralização', to: '/planning' },
    { label: 'Histórico de Ajustes' },
  ],
  '/curation': [{ label: 'Nova Matéria & Listas' }],
  '/curation/new': [
    { label: 'Nova Matéria & Listas', to: '/curation' },
    { label: 'Nova Matéria' },
  ],
  '/feynman': [{ label: 'Validação Ativa (Feynman)' }],
  '/mindmap': [{ label: 'Mapa Mental Dinâmico' }],
  '/exam-review': [
    { label: 'Mapa Mental Dinâmico', to: '/mindmap' },
    { label: 'Modo Revisão de Prova' },
  ],
  '/settings': [{ label: 'Configurações e Metas' }],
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
  const { isAuthenticated, isLoading } = useAuth();
  const navigate = useNavigate();

  const isPublicRoute = PUBLIC_ROUTES.has(pathname);

  useEffect(() => {
    if (!isPublicRoute && !isLoading && !isAuthenticated) {
      void navigate({ to: '/login', replace: true });
    }
  }, [isAuthenticated, isLoading, isPublicRoute, navigate]);

  if (isPublicRoute) {
    return <Outlet />;
  }

  if (isLoading || !isAuthenticated) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-notebook-paper text-notebook-graphite">
        <Loader2 className="h-7 w-7 animate-spin text-notebook-accent" aria-hidden="true" />
      </div>
    );
  }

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

const loginRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/login',
  component: LoginPage,
});

const authCallbackRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/auth/callback',
  component: AuthCallbackPage,
});

const homeRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: HomePage,
});

const onboardingRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/onboarding',
  component: OnboardingPage,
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

const catalogRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/catalog',
  component: CurriculumCatalogPage,
});

const curriculumRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/curriculum',
  component: CurriculumCatalogPage,
});

const planningRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/planning',
  component: DegreeMatrixPage,
});

const planningGradeRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/planning/grade',
  component: RecordGradePage,
});

const planningHistoryRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/planning/history',
  component: AdjustmentHistoryPage,
});

const curationRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/curation',
  component: CourseCurationPage,
});

const newCourseRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/curation/new',
  component: NewCoursePage,
});

const feynmanRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/feynman',
  component: FeynmanValidationPage,
});

const mindMapRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/mindmap',
  component: MindMapPage,
});

const examReviewRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/exam-review',
  component: ExamReviewPage,
});

const settingsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/settings',
  component: SettingsPage,
});

const routeTree = rootRoute.addChildren([
  loginRoute,
  authCallbackRoute,
  homeRoute,
  onboardingRoute,
  remindersRoute,
  newReminderRoute,
  editReminderRoute,
  notebookRoute,
  catalogRoute,
  curriculumRoute,
  planningRoute,
  planningGradeRoute,
  planningHistoryRoute,
  curationRoute,
  newCourseRoute,
  feynmanRoute,
  mindMapRoute,
  examReviewRoute,
  settingsRoute,
]);

export const router = createRouter({ routeTree });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
