import {
  Bell,
  BookOpen,
  Brain,
  ClipboardCheck,
  GraduationCap,
  History,
  Home,
  LogOut,
  Network,
  PlusCircle,
  Settings,
  X,
} from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useAuth } from '@shared/auth/authContext';

export interface SideMenuDrawerProps {
  isOpen: boolean;
  onClose: () => void;
}

const NAVIGATION_ITEMS = [
  { label: 'Home', to: '/', icon: Home },
  { label: 'Catálogo UFABC', to: '/catalog', icon: GraduationCap },
  { label: 'Histórico', to: '/planning', icon: History },
  { label: 'Lembretes', to: '/reminders', icon: Bell },
  { label: 'Caderno', to: '/notebook', icon: BookOpen },
  { label: 'Validação Ativa (Feynman)', to: '/feynman', icon: Brain },
  { label: 'Mapa Mental', to: '/mindmap', icon: Network },
  { label: 'Revisão de Prova', to: '/exam-review', icon: ClipboardCheck },
  { label: 'Nova Matéria', to: '/curation/new', icon: PlusCircle },
  { label: 'Configurações e Metas', to: '/settings', icon: Settings },
] as const;

export function SideMenuDrawer({ isOpen, onClose }: SideMenuDrawerProps) {
  const { user, logout } = useAuth();

  if (!isOpen) {
    return null;
  }

  return (
    <div className="fixed inset-0 z-50 flex">
      <div
        className="fixed inset-0 bg-slate-900/40 backdrop-blur-[1px]"
        onClick={onClose}
        aria-hidden="true"
      />

      <aside
        aria-label="Menu lateral principal"
        className="relative z-10 flex w-72 max-w-[85vw] flex-col border-r border-notebook-rule bg-notebook-paper shadow-xl"
      >
        <div className="flex h-14 items-center justify-between border-b border-notebook-rule px-4">
          <span className="font-handwritten text-2xl font-bold text-notebook-accent">
            Publica+
          </span>
          <button
            type="button"
            onClick={onClose}
            aria-label="Fechar menu lateral"
            className="inline-flex h-8 w-8 items-center justify-center rounded-lg text-notebook-graphite hover:bg-slate-200/70"
          >
            <X className="h-5 w-5" aria-hidden="true" />
          </button>
        </div>

        {user && (
          <div className="border-b border-notebook-rule px-4 py-3">
            <p className="text-sm font-semibold text-notebook-ink truncate">
              {user.name}
            </p>
            <p className="text-xs text-notebook-graphite truncate">{user.email}</p>
          </div>
        )}

        <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-1">
          {NAVIGATION_ITEMS.map((item) => {
            const Icon = item.icon;
            return (
              <Link
                key={item.to}
                to={item.to}
                onClick={onClose}
                activeProps={{
                  className: 'bg-blue-50 text-notebook-accent font-semibold',
                }}
                className="flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm text-notebook-ink hover:bg-slate-200/60 transition-colors"
              >
                <Icon className="h-5 w-5 shrink-0" aria-hidden="true" />
                <span>{item.label}</span>
              </Link>
            );
          })}
        </nav>

        <div className="border-t border-notebook-rule p-3">
          <button
            type="button"
            onClick={() => {
              onClose();
              void logout();
            }}
            className="flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium text-red-700 hover:bg-red-50 transition-colors"
          >
            <LogOut className="h-5 w-5 shrink-0" aria-hidden="true" />
            <span>Sair da conta</span>
          </button>
        </div>
      </aside>
    </div>
  );
}
