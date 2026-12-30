import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { AlertCircle, Loader2 } from 'lucide-react';
import { useAuth } from '@shared/auth/authContext';

export function AuthCallbackPage() {
  const { completeLogin } = useAuth();
  const navigate = useNavigate();
  const hasProcessedRef = useRef(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    if (hasProcessedRef.current) {
      return;
    }
    hasProcessedRef.current = true;

    completeLogin()
      .then(() => {
        void navigate({ to: '/reminders', replace: true });
      })
      .catch(() => {
        setErrorMessage(
          'Não foi possível concluir a autenticação OIDC. Tente entrar novamente.'
        );
      });
  }, [completeLogin, navigate]);

  return (
    <div className="min-h-screen flex items-center justify-center bg-notebook-paper px-4 text-notebook-ink notebook-sheet">
      <div className="w-full max-w-sm rounded-2xl border border-notebook-rule bg-notebook-paper/95 p-8 text-center shadow-sm">
        {errorMessage ? (
          <div className="space-y-4">
            <AlertCircle
              className="mx-auto h-10 w-10 text-red-600"
              aria-hidden="true"
            />
            <p className="text-sm font-medium text-red-700">{errorMessage}</p>
            <Link
              to="/login"
              className="inline-flex items-center justify-center rounded-lg bg-notebook-accent px-4 py-2 text-sm font-semibold text-white hover:opacity-90 transition-opacity"
            >
              Voltar para o login
            </Link>
          </div>
        ) : (
          <div className="space-y-3">
            <Loader2
              className="mx-auto h-8 w-8 animate-spin text-notebook-accent"
              aria-hidden="true"
            />
            <p className="text-sm font-medium text-notebook-graphite">
              Autenticando sua conta...
            </p>
          </div>
        )}
      </div>
    </div>
  );
}
