import { ChevronRight, Menu } from 'lucide-react';
import { Link } from '@tanstack/react-router';

export interface BreadcrumbItem {
  label: string;
  to?: string;
}

export interface GlobalHeaderProps {
  onOpenMenu: () => void;
  breadcrumb?: BreadcrumbItem[];
}

export function GlobalHeader({
  onOpenMenu,
  breadcrumb = [],
}: GlobalHeaderProps) {
  return (
    <header className="sticky top-0 z-30 flex h-14 items-center border-b border-notebook-rule bg-notebook-paper/95 px-4 backdrop-blur-sm">
      <div className="flex items-center gap-3 min-w-0">
        <button
          type="button"
          onClick={onOpenMenu}
          aria-label="Abrir menu lateral"
          className="inline-flex h-9 w-9 items-center justify-center rounded-lg text-notebook-ink hover:bg-slate-200/70 transition-colors"
        >
          <Menu className="h-5 w-5" aria-hidden="true" />
        </button>

        <Link
          to="/"
          className="font-handwritten text-2xl font-bold tracking-tight text-notebook-accent hover:opacity-85 transition-opacity shrink-0"
        >
          Publica+
        </Link>

        {breadcrumb.length > 0 && (
          <nav
            aria-label="Navegação estrutural"
            className="flex items-center gap-1.5 min-w-0 overflow-hidden"
          >
            {breadcrumb.map((item, index) => (
              <div
                key={`${item.label}-${index}`}
                className="flex items-center gap-1.5 min-w-0"
              >
                <ChevronRight
                  className="h-4 w-4 text-notebook-graphite shrink-0"
                  aria-hidden="true"
                />
                {item.to ? (
                  <Link
                    to={item.to}
                    className="truncate text-sm font-medium text-notebook-graphite hover:text-notebook-accent transition-colors"
                  >
                    {item.label}
                  </Link>
                ) : (
                  <span className="truncate text-sm font-semibold text-notebook-ink">
                    {item.label}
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
