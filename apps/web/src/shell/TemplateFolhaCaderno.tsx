import { useState, type ReactNode } from 'react';
import { CabecalhoGlobal, type ItemBreadcrumb } from '@shell/CabecalhoGlobal';
import { MenuLateralDrawer } from '@shell/MenuLateralDrawer';

export interface TemplateFolhaCadernoProps {
  breadcrumb?: ItemBreadcrumb[];
  children: ReactNode;
}

export function TemplateFolhaCaderno({
  breadcrumb,
  children,
}: TemplateFolhaCadernoProps) {
  const [menuAberto, setMenuAberto] = useState(false);

  return (
    <div className="min-h-screen flex flex-col bg-caderno-papel text-caderno-tinta">
      <CabecalhoGlobal
        aoAbrirMenu={() => setMenuAberto(true)}
        breadcrumb={breadcrumb}
      />
      <MenuLateralDrawer
        aberto={menuAberto}
        aoFechar={() => setMenuAberto(false)}
      />

      <div className="flex flex-1 min-h-0">
        {/* Espiral lateral do caderno */}
        <div
          aria-hidden="true"
          className="hidden sm:block w-6 shrink-0 espiral-caderno border-r border-caderno-pauta/70 bg-caderno-papel"
        />

        {/* Folha pautada com margem vermelha */}
        <main className="flex-1 folha-pautada">
          <div className="min-h-full sm:ml-10 margem-vermelha px-4 py-6 sm:px-8">
            <div className="mx-auto max-w-6xl">{children}</div>
          </div>
        </main>
      </div>
    </div>
  );
}
