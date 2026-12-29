import type { ButtonHTMLAttributes, ReactNode } from 'react';
import type { LucideIcon } from 'lucide-react';

type VarianteBotao = 'primario' | 'secundario' | 'fantasma' | 'perigo';
type TamanhoBotao = 'sm' | 'md' | 'lg';

export interface BotaoProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: VarianteBotao;
  tamanho?: TamanhoBotao;
  icone?: LucideIcon;
  children?: ReactNode;
}

const ESTILOS_VARIANTE: Record<VarianteBotao, string> = {
  primario: 'bg-caderno-destaque text-white hover:bg-blue-700 border-transparent shadow-sm',
  secundario:
    'bg-white/90 text-caderno-tinta border-slate-300 hover:bg-slate-50 shadow-sm',
  fantasma: 'bg-transparent text-caderno-tinta border-transparent hover:bg-slate-200/60',
  perigo: 'bg-red-600 text-white hover:bg-red-700 border-transparent shadow-sm',
};

const ESTILOS_TAMANHO: Record<TamanhoBotao, string> = {
  sm: 'px-2.5 py-1.5 text-xs gap-1.5',
  md: 'px-3.5 py-2 text-sm gap-2',
  lg: 'px-5 py-2.5 text-base gap-2.5',
};

export function Botao({
  variante = 'primario',
  tamanho = 'md',
  icone: Icone,
  className = '',
  children,
  ...props
}: BotaoProps) {
  return (
    <button
      type="button"
      className={`inline-flex items-center justify-center rounded-lg border font-medium transition-colors focus:outline-none focus:ring-2 focus:ring-caderno-destaque/40 disabled:opacity-50 disabled:pointer-events-none ${ESTILOS_VARIANTE[variante]} ${ESTILOS_TAMANHO[tamanho]} ${className}`}
      {...props}
    >
      {Icone && <Icone className="h-4 w-4 shrink-0" aria-hidden="true" />}
      {children}
    </button>
  );
}
