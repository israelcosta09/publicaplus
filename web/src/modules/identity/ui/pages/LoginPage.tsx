import { useEffect, useState } from 'react';
import { useNavigate } from '@tanstack/react-router';
import { KeyRound, Loader2 } from 'lucide-react';
import { useAuth, type OidcIdentityProvider } from '@shared/auth/authContext';

function GoogleLogoSvg() {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-5 w-5 shrink-0"
      aria-hidden="true"
      focusable="false"
    >
      <path
        fill="#4285F4"
        d="M23.49 12.27c0-.79-.07-1.54-.19-2.27H12v4.51h6.47c-.29 1.48-1.14 2.73-2.4 3.58v3h3.86c2.26-2.09 3.56-5.17 3.56-8.82z"
      />
      <path
        fill="#34A853"
        d="M12 24c3.24 0 5.95-1.08 7.93-2.91l-3.86-3c-1.08.72-2.45 1.16-4.07 1.16-3.13 0-5.78-2.11-6.73-4.96H1.29v3.09C3.26 21.3 7.31 24 12 24z"
      />
      <path
        fill="#FBBC05"
        d="M5.27 14.29c-.25-.72-.38-1.49-.38-2.29s.14-1.57.38-2.29V6.62H1.29C.47 8.24 0 10.06 0 12s.47 3.76 1.29 5.38l3.98-3.09z"
      />
      <path
        fill="#EA4335"
        d="M12 4.75c1.77 0 3.35.61 4.6 1.8l3.42-3.42C17.95 1.19 15.24 0 12 0 7.31 0 3.26 2.7 1.29 6.62l3.98 3.09c.95-2.85 3.6-4.96 6.73-4.96z"
      />
    </svg>
  );
}

function AppleLogoSvg() {
  return (
    <svg
      viewBox="0 0 24 24"
      className="h-5 w-5 shrink-0 fill-current"
      aria-hidden="true"
      focusable="false"
    >
      <path d="M17.05 20.28c-.98.95-2.05.8-3.08.35-1.09-.46-2.09-.48-3.24 0-1.44.62-2.2.44-3.06-.35C2.79 15.25 3.51 7.59 9.05 7.31c1.35.07 2.29.74 3.08.8 1.18-.24 2.31-.93 3.57-.84 1.51.12 2.65.72 3.4 1.8-3.12 1.87-2.38 5.98.48 7.13-.57 1.5-1.31 2.99-2.54 4.09zM12.03 7.25c-.15-2.23 1.66-4.07 3.74-4.25.29 2.58-2.34 4.5-3.74 4.25z" />
    </svg>
  );
}

function MicrosoftLogoSvg() {
  return (
    <svg
      viewBox="0 0 21 21"
      className="h-5 w-5 shrink-0"
      aria-hidden="true"
      focusable="false"
    >
      <rect x="1" y="1" width="9" height="9" fill="#F25022" />
      <rect x="11" y="1" width="9" height="9" fill="#7FBA00" />
      <rect x="1" y="11" width="9" height="9" fill="#00A4EF" />
      <rect x="11" y="11" width="9" height="9" fill="#FFB900" />
    </svg>
  );
}

export function LoginPage() {
  const { isAuthenticated, isLoading, loginWithProvider } = useAuth();
  const navigate = useNavigate();
  const [pendingProvider, setPendingProvider] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!isLoading && isAuthenticated) {
      void navigate({ to: '/reminders', replace: true });
    }
  }, [isAuthenticated, isLoading, navigate]);

  const handleLogin = async (provider?: OidcIdentityProvider) => {
    setErrorMessage(null);
    setPendingProvider(provider ?? 'keycloak');
    try {
      await loginWithProvider(provider);
    } catch {
      setErrorMessage(
        'Não foi possível conectar ao provedor de autenticação. Tente novamente.'
      );
      setPendingProvider(null);
    }
  };

  return (
    <div className="min-h-screen flex bg-notebook-paper text-notebook-ink">
      {/* Lateral notebook spiral */}
      <div
        aria-hidden="true"
        className="hidden sm:block w-6 shrink-0 notebook-spiral border-r border-notebook-rule/70 bg-notebook-paper"
      />

      {/* Ruled notebook sheet with red margin */}
      <main className="flex-1 notebook-sheet">
        <div className="min-h-screen sm:ml-10 notebook-red-margin flex items-center justify-center px-4 py-12 sm:px-8">
          <section className="w-full max-w-md rounded-2xl border border-notebook-rule bg-notebook-paper/95 p-8 shadow-sm backdrop-blur-xs">
            <header className="mb-8 text-center">
              <h1 className="font-handwritten text-5xl font-bold tracking-tight text-notebook-accent">
                Publica+
              </h1>
              <p className="mt-2 text-base text-notebook-graphite">
                Seu caderno inteligente na UFABC
              </p>
            </header>

            {errorMessage && (
              <div
                role="alert"
                className="mb-5 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700"
              >
                {errorMessage}
              </div>
            )}

            <div className="space-y-3">
              <button
                type="button"
                disabled={pendingProvider !== null}
                onClick={() => void handleLogin('google')}
                className="flex w-full items-center justify-center gap-3 rounded-xl border border-notebook-rule bg-white px-4 py-3 text-sm font-semibold text-notebook-ink shadow-xs transition-colors hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-60"
              >
                {pendingProvider === 'google' ? (
                  <Loader2 className="h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
                ) : (
                  <GoogleLogoSvg />
                )}
                <span>Continuar com Google</span>
              </button>

              <button
                type="button"
                disabled={pendingProvider !== null}
                onClick={() => void handleLogin('apple')}
                className="flex w-full items-center justify-center gap-3 rounded-xl border border-slate-900 bg-slate-900 px-4 py-3 text-sm font-semibold text-white shadow-xs transition-colors hover:bg-slate-800 disabled:cursor-not-allowed disabled:opacity-60"
              >
                {pendingProvider === 'apple' ? (
                  <Loader2 className="h-5 w-5 animate-spin text-white" aria-hidden="true" />
                ) : (
                  <AppleLogoSvg />
                )}
                <span>Continuar com Apple</span>
              </button>

              <button
                type="button"
                disabled={pendingProvider !== null}
                onClick={() => void handleLogin('microsoft')}
                className="flex w-full items-center justify-center gap-3 rounded-xl border border-notebook-rule bg-white px-4 py-3 text-sm font-semibold text-notebook-ink shadow-xs transition-colors hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-60"
              >
                {pendingProvider === 'microsoft' ? (
                  <Loader2 className="h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
                ) : (
                  <MicrosoftLogoSvg />
                )}
                <span>Continuar com Microsoft Entra ID</span>
              </button>
            </div>

            <div className="mt-6 border-t border-notebook-rule/80 pt-5 text-center">
              <button
                type="button"
                disabled={pendingProvider !== null}
                onClick={() => void handleLogin()}
                className="inline-flex items-center justify-center gap-2 text-xs font-medium text-notebook-graphite underline-offset-4 hover:text-notebook-accent hover:underline disabled:cursor-not-allowed disabled:opacity-60"
              >
                <KeyRound className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
                <span>Entrar com conta institucional (Keycloak)</span>
              </button>
            </div>
          </section>
        </div>
      </main>
    </div>
  );
}
