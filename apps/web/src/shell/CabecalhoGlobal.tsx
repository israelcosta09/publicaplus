import { ChevronRight, Menu } from 'lucide-react';
import { Link } from '@tanstack/react-router';

export interface ItemBreadcrumb {
  rotulo: string;
  para?: string;
}

export interface CabecalhoGlobalProps {
  aoAbrirMenu: () => void;
  breadcrumb?: ItemBreadcrumb[];
}

export function CabecalhoGlobal({
  aoAbrirMenu,
  breadcrumb = [],
}: CabecalhoGlobalProps) {
  return (
    <header className="sticky top-0 z-30 flex h-14 items-center border-b border-caderno-pauta bg-caderno-papel/95 px-4 backdrop-blur-sm">
      <div className="flex items-center gap-3 min-w-0">
        <button
          type="button"
          onClick={aoAbrirMenu}
          aria-label="Abrir menu lateral"
          className="inline-flex h-9 w-9 items-center justify-center rounded-lg text-caderno-tinta hover:bg-slate-200/70 transition-colors"
        >
          <Menu className="h-5 w-5" aria-hidden="true" />
        </button>

        <Link
          to="/"
          className="fonte-manuscrita text-2xl font-bold tracking-tight text-caderno-destaque hover:opacity-85 transition-opacity shrink-0"
        >
          Publica+
        </Link>

        {breadcrumb.length > 0 && (
          <nav aria-label="Navegação estrutural" className="flex items-center gap-1.5 min-w-0 overflow-hidden">
            {breadcrumb.map((item, indice) => (
              <div key={`${item.rotulo}-${indice}`} className="flex items-center gap-1.5 min-w-0">
                <ChevronRight className="h-4 w-4 text-caderno-grafite shrink-0" aria-hidden="true" />
                {item.para ? (
                  <Link
                    to={item.para}
                    className="truncate text-sm font-medium text-caderno-grafite hover:text-caderno-destaque transition-colors"
                  >
                    {item.rotulo}
                  </Link>
                ) : (
                  <span className="truncate text-sm font-semibold text-caderno-tinta">
                    {item.rotulo}
                  </span>
                )}
              </div>
            ))}
          </nav>
        )}
      </div>
    </header>
  );
}
