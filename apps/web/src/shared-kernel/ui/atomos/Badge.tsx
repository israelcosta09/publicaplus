import type { ReactNode } from 'react';
import type { LucideIcon } from 'lucide-react';

export type VarianteBadge = 'neutro' | 'azul' | 'verde' | 'amarelo' | 'vermelho' | 'roxo';

export interface BadgeProps {
  variante?: VarianteBadge;
  icone?: LucideIcon;
  children: ReactNode;
  className?: string;
}

const ESTILOS_BADGE: Record<VarianteBadge, string> = {
  neutro: 'bg-slate-100 text-slate-700 border-slate-300',
  azul: 'bg-blue-50 text-blue-700 border-blue-200',
  verde: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  amarelo: 'bg-amber-50 text-amber-800 border-amber-300',
  vermelho: 'bg-red-50 text-red-700 border-red-200',
  roxo: 'bg-purple-50 text-purple-700 border-purple-200',
};

export function Badge({
  variante = 'neutro',
  icone: Icone,
  children,
  className = '',
}: BadgeProps) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-0.5 text-xs font-medium ${ESTILOS_BADGE[variante]} ${className}`}
    >
      {Icone && <Icone className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />}
      {children}
    </span>
  );
}
