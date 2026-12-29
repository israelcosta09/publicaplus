import {
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  useRouterState,
} from '@tanstack/react-router';
import { TemplateFolhaCaderno } from '@shell/TemplateFolhaCaderno';
import type { ItemBreadcrumb } from '@shell/CabecalhoGlobal';
import { PaginaMuralLembretes } from '@modulos/consolidacao-revisao-lembretes/ui/paginas/PaginaMuralLembretes';
import { PaginaCaderno } from '@modulos/estudo-caderno-diagnostico/ui/paginas/PaginaCaderno';
import { PaginaCatalogoCurricular } from '@modulos/catalogo-curricular/ui/paginas/PaginaCatalogoCurricular';
import { PaginaPlanejamento } from '@modulos/planejamento-integralizacao/ui/paginas/PaginaPlanejamento';
import { PaginaCuradoriaListas } from '@modulos/curadoria-planos-listas/ui/paginas/PaginaCuradoriaListas';

const BREADCRUMB_POR_ROTA: Record<string, ItemBreadcrumb[]> = {
  '/': [{ rotulo: 'Mural de Lembretes' }],
  '/lembretes': [{ rotulo: 'Mural de Lembretes' }],
  '/caderno': [{ rotulo: 'Caderno Inteligente' }],
  '/formacao': [{ rotulo: 'Formação & Catálogo' }],
  '/historico': [{ rotulo: 'Histórico & Integralização' }],
  '/nova-materia': [{ rotulo: 'Nova Matéria & Listas' }],
  '/configuracoes': [{ rotulo: 'Configurações' }],
};

function LayoutRaiz() {
  const pathname = useRouterState({ select: (s) => s.location.pathname });
  const breadcrumb = BREADCRUMB_POR_ROTA[pathname] ?? [];

  return (
    <TemplateFolhaCaderno breadcrumb={breadcrumb}>
      <Outlet />
    </TemplateFolhaCaderno>
  );
}

const rotaRaiz = createRootRoute({
  component: LayoutRaiz,
});

const rotaHome = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/',
  component: PaginaMuralLembretes,
});

const rotaLembretes = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/lembretes',
  component: PaginaMuralLembretes,
});

const rotaCaderno = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/caderno',
  component: PaginaCaderno,
});

const rotaFormacao = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/formacao',
  component: PaginaCatalogoCurricular,
});

const rotaHistorico = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/historico',
  component: PaginaPlanejamento,
});

const rotaNovaMateria = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/nova-materia',
  component: PaginaCuradoriaListas,
});

const rotaConfiguracoes = createRoute({
  getParentRoute: () => rotaRaiz,
  path: '/configuracoes',
  component: () => (
    <section className="space-y-2">
      <h1 className="text-2xl font-bold text-caderno-tinta">Configurações</h1>
      <p className="text-sm text-caderno-grafite">
        Preferências de conta, S Pen e integração com o Keycloak.
      </p>
    </section>
  ),
});

const arvoreRotas = rotaRaiz.addChildren([
  rotaHome,
  rotaLembretes,
  rotaCaderno,
  rotaFormacao,
  rotaHistorico,
  rotaNovaMateria,
  rotaConfiguracoes,
]);

export const roteador = createRouter({ routeTree: arvoreRotas });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof roteador;
  }
}
