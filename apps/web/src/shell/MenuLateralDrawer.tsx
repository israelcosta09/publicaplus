import {
  Bell,
  BookOpen,
  GraduationCap,
  History,
  Home,
  LogOut,
  PlusCircle,
  Settings,
  X,
} from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useAuth } from '@shared/autenticacao/contextoAuth';

export interface MenuLateralDrawerProps {
  aberto: boolean;
  aoFechar: () => void;
}

const ITENS_NAVEGACAO = [
  { rotulo: 'Home', para: '/', icone: Home },
  { rotulo: 'Formação', para: '/formacao', icone: GraduationCap },
  { rotulo: 'Histórico', para: '/historico', icone: History },
  { rotulo: 'Lembretes', para: '/lembretes', icone: Bell },
  { rotulo: 'Caderno', para: '/caderno', icone: BookOpen },
  { rotulo: 'Nova Matéria', para: '/nova-materia', icone: PlusCircle },
  { rotulo: 'Configurações', para: '/configuracoes', icone: Settings },
] as const;

export function MenuLateralDrawer({ aberto, aoFechar }: MenuLateralDrawerProps) {
  const { usuario, sair } = useAuth();

  if (!aberto) {
    return null;
  }

  return (
    <div className="fixed inset-0 z-50 flex">
      <div
        className="fixed inset-0 bg-slate-900/40 backdrop-blur-[1px]"
        onClick={aoFechar}
        aria-hidden="true"
      />

      <aside
        aria-label="Menu lateral principal"
        className="relative z-10 flex w-72 max-w-[85vw] flex-col border-r border-caderno-pauta bg-caderno-papel shadow-xl"
      >
        <div className="flex h-14 items-center justify-between border-b border-caderno-pauta px-4">
          <span className="fonte-manuscrita text-2xl font-bold text-caderno-destaque">
            Publica+
          </span>
          <button
            type="button"
            onClick={aoFechar}
            aria-label="Fechar menu lateral"
            className="inline-flex h-8 w-8 items-center justify-center rounded-lg text-caderno-grafite hover:bg-slate-200/70"
          >
            <X className="h-5 w-5" aria-hidden="true" />
          </button>
        </div>

        {usuario && (
          <div className="border-b border-caderno-pauta px-4 py-3">
            <p className="text-sm font-semibold text-caderno-tinta truncate">{usuario.nome}</p>
            <p className="text-xs text-caderno-grafite truncate">{usuario.email}</p>
          </div>
        )}

        <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-1">
          {ITENS_NAVEGACAO.map((item) => {
            const Icone = item.icone;
            return (
              <Link
                key={item.para}
                to={item.para}
                onClick={aoFechar}
                activeProps={{
                  className: 'bg-blue-50 text-caderno-destaque font-semibold',
                }}
                className="flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm text-caderno-tinta hover:bg-slate-200/60 transition-colors"
              >
                <Icone className="h-5 w-5 shrink-0" aria-hidden="true" />
                <span>{item.rotulo}</span>
              </Link>
            );
          })}
        </nav>

        <div className="border-t border-caderno-pauta p-3">
          <button
            type="button"
            onClick={() => {
              sair();
              aoFechar();
            }}
            className="flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium text-red-700 hover:bg-red-50 transition-colors"
          >
            <LogOut className="h-5 w-5 shrink-0" aria-hidden="true" />
            <span>Sair</span>
          </button>
        </div>
      </aside>
    </div>
  );
}
