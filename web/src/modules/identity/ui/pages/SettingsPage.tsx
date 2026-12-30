import { Link } from '@tanstack/react-router';
import {
  Award,
  FileUp,
  GraduationCap,
  LogOut,
  ShieldCheck,
  Target,
} from 'lucide-react';
import { useAuth } from '@shared/auth/authContext';
import { StudentProfile } from '@modules/identity/entities/StudentProfile';

const DEGREE_GOALS = [
  {
    id: 'bct',
    credits: '108 créditos',
    program: 'BC&T',
    description: 'Bacharelado em Ciência e Tecnologia (Formação Interdisciplinar)',
    icon: GraduationCap,
  },
  {
    id: 'aero',
    credits: '202 créditos',
    program: 'Eng. Aeroespacial',
    description: 'Formação Específica em Engenharia Aeroespacial',
    icon: Award,
  },
  {
    id: 'total',
    credits: '310 créditos',
    program: 'Total',
    description: 'Meta acumulada de integralização curricular na UFABC',
    icon: Target,
  },
] as const;

export function SettingsPage() {
  const { user, logout } = useAuth();
  const profile = user ? StudentProfile.fromAuthenticatedUser(user) : null;

  return (
    <div className="space-y-8">
      <header className="space-y-1">
        <h1 className="text-2xl font-bold text-notebook-ink">
          Configurações e Metas
        </h1>
        <p className="text-sm text-notebook-graphite">
          Gerencie sua identidade conectada e acompanhe as metas de integralização na UFABC.
        </p>
      </header>

      {/* Perfil Conectado (OIDC) */}
      <section className="rounded-2xl border border-notebook-rule bg-white/80 p-6 shadow-xs">
        <div className="mb-4 flex items-center gap-2">
          <ShieldCheck className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
          <h2 className="text-lg font-semibold text-notebook-ink">
            Perfil Conectado (OIDC)
          </h2>
        </div>

        {profile && (
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex items-center gap-4 min-w-0">
              {profile.renderAvatar('lg')}
              <div className="min-w-0">
                <p className="truncate text-base font-semibold text-notebook-ink">
                  {profile.name}
                </p>
                <p className="truncate text-sm text-notebook-graphite">
                  {profile.email || 'E-mail não informado pelo provedor'}
                </p>
              </div>
            </div>

            <button
              type="button"
              onClick={() => void logout()}
              className="inline-flex items-center justify-center gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-2.5 text-sm font-semibold text-red-700 transition-colors hover:bg-red-100"
            >
              <LogOut className="h-4 w-4 shrink-0" aria-hidden="true" />
              <span>Sair da Conta</span>
            </button>
          </div>
        )}
      </section>

      {/* Vínculo UFABC e Metas de Integralização */}
      <section className="rounded-2xl border border-notebook-rule bg-white/80 p-6 shadow-xs">
        <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2">
            <GraduationCap className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
            <h2 className="text-lg font-semibold text-notebook-ink">
              Vínculo UFABC e Metas de Integralização
            </h2>
          </div>

          <Link
            to="/onboarding"
            className="inline-flex items-center gap-2 rounded-xl border border-notebook-rule bg-notebook-paper/70 px-4 py-2 text-sm font-semibold text-notebook-ink transition-colors hover:border-notebook-accent hover:bg-notebook-paper"
          >
            <FileUp className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
            <span>Atualizar Histórico SIGAA</span>
          </Link>
        </div>

        <div className="grid gap-4 sm:grid-cols-3">
          {DEGREE_GOALS.map((goal) => {
            const Icon = goal.icon;
            return (
              <article
                key={goal.id}
                className="rounded-xl border border-notebook-rule bg-notebook-paper/70 p-4"
              >
                <div className="mb-2 flex items-center gap-2 text-notebook-accent">
                  <Icon className="h-5 w-5 shrink-0" aria-hidden="true" />
                  <span className="text-xs font-semibold uppercase tracking-wide">
                    {goal.program}
                  </span>
                </div>
                <p className="text-xl font-bold text-notebook-ink">
                  {goal.credits} {goal.program}
                </p>
                <p className="mt-1 text-xs text-notebook-graphite">
                  {goal.description}
                </p>
              </article>
            );
          })}
        </div>
      </section>
    </div>
  );
}
