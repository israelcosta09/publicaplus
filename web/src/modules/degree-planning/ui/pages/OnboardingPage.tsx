import { useState, type ChangeEvent, type FormEvent } from 'react';
import { useNavigate } from '@tanstack/react-router';
import {
  AlertCircle,
  BookOpenCheck,
  FileUp,
  GraduationCap,
  Loader2,
  ShieldCheck,
  UserCheck,
} from 'lucide-react';
import { useAuth } from '@shared/auth/authContext';
import type { InterdisciplinaryDegree } from '../../entities/DegreePlan';
import {
  useCreateManualDegreePlan,
  useImportSigaaPdf,
} from '../queries/useDegreePlan';
import { coursePreparationGateway } from '@modules/study-notebook/gateways/coursePreparationGateway';

const SPECIFIC_DEGREES: Record<InterdisciplinaryDegree, string[]> = {
  BCT: [
    'Engenharia Aeroespacial',
    'Ciência da Computação',
    'Engenharia de Informação',
    'Engenharia Biomédica',
    'Engenharia de Energia',
    'Engenharia de Materiais',
    'Engenharia de Gestão',
    'Neurociência',
    'Matemática',
    'Física',
  ],
  BCH: [
    'Ciências Econômicas',
    'Relações Internacionais',
    'Políticas Públicas',
    'Planejamento Territorial',
    'Filosofia',
  ],
};

function getCurrentUfabcQuarter(now: Date = new Date()): {
  year: number;
  quarter: 1 | 2 | 3;
} {
  const year = now.getFullYear();
  const month = now.getMonth() + 1; // 1..12
  const quarter: 1 | 2 | 3 = month <= 4 ? 1 : month <= 8 ? 2 : 3;
  return { year, quarter };
}

function getUpcomingQuarters(now: Date = new Date(), count = 3): string[] {
  let { year, quarter } = getCurrentUfabcQuarter(now);
  const result: string[] = [];

  for (let i = 0; i < count; i += 1) {
    result.push(`${year}.${quarter}`);
    if (quarter === 3) {
      year += 1;
      quarter = 1;
    } else {
      quarter = (quarter + 1) as 1 | 2 | 3;
    }
  }

  return result;
}

const QUARTERS = getUpcomingQuarters();

export function OnboardingPage() {
  const { user } = useAuth();
  const navigate = useNavigate();

  const [interdisciplinaryDegree, setInterdisciplinaryDegree] =
    useState<InterdisciplinaryDegree>('BCT');
  const [specificDegree, setSpecificDegree] = useState<string>(
    SPECIFIC_DEGREES.BCT[0]
  );
  const [currentQuarter, setCurrentQuarter] = useState<string>(QUARTERS[0]);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const createManualMutation = useCreateManualDegreePlan();
  const importSigaaMutation = useImportSigaaPdf();

  const isSubmitting =
    createManualMutation.isPending || importSigaaMutation.isPending;

  const handleInterdisciplinaryChange = (degree: InterdisciplinaryDegree) => {
    setInterdisciplinaryDegree(degree);
    setSpecificDegree(SPECIFIC_DEGREES[degree][0]);
  };

  const handleFileChange = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0] ?? null;
    setSelectedFile(file);
    setErrorMessage(null);
  };

  const handleImportSigaa = async (event: FormEvent) => {
    event.preventDefault();
    if (!selectedFile) {
      setErrorMessage(
        'Selecione o arquivo do Histórico SIGAA (.pdf ou .txt) para continuar.'
      );
      return;
    }

    setErrorMessage(null);
    try {
      const plan = await importSigaaMutation.mutateAsync({
        file: selectedFile,
        meta: {
          interdisciplinaryDegree,
          specificDegree,
          currentQuarter,
        },
      });
      // Trigger async Wolverine preparation for all planned courses in the current quarter
      for (const course of plan.currentQuarterCourses()) {
        void coursePreparationGateway
          .startPreparation(course.courseCode, [
            `Fundamentos de ${course.courseName}`,
            `Aplicações de ${course.courseName}`,
          ])
          .catch(() => undefined);
      }
      void navigate({ to: '/', replace: true });
    } catch {
      setErrorMessage(
        'Não foi possível importar o Histórico SIGAA. Verifique o arquivo e tente novamente.'
      );
    }
  };

  const handleManualSetup = async () => {
    setErrorMessage(null);
    try {
      await createManualMutation.mutateAsync({
        interdisciplinaryDegree,
        specificDegree,
        currentQuarter,
      });
      void navigate({ to: '/', replace: true });
    } catch {
      setErrorMessage(
        'Não foi possível salvar seu plano acadêmico. Tente novamente.'
      );
    }
  };

  return (
    <section className="mx-auto max-w-2xl space-y-6 pb-8">
      <header className="space-y-2 border-b border-notebook-rule pb-4">
        <div className="flex items-center gap-2.5">
          <GraduationCap
            className="h-6 w-6 text-notebook-accent"
            aria-hidden="true"
          />
          <h1 className="text-2xl font-bold text-notebook-ink">
            Configure seu caderno UFABC
          </h1>
        </div>
        <p className="text-sm text-notebook-graphite">
          Informe seu bacharelado e quadrimestre atual para montarmos sua grade
          inteligente.
        </p>
      </header>

      {user && (
        <div className="flex items-center gap-3 rounded-xl border border-notebook-rule bg-white/75 px-4 py-3">
          <UserCheck
            className="h-5 w-5 shrink-0 text-notebook-accent"
            aria-hidden="true"
          />
          <div className="min-w-0">
            <p className="truncate text-sm font-semibold text-notebook-ink">
              {user.name}
            </p>
            {user.email && (
              <p className="truncate text-xs text-notebook-graphite">
                {user.email}
              </p>
            )}
          </div>
        </div>
      )}

      {errorMessage && (
        <div
          role="alert"
          className="flex items-start gap-2.5 rounded-xl border border-red-300 bg-red-50/90 px-4 py-3 text-sm text-red-800"
        >
          <AlertCircle
            className="mt-0.5 h-4 w-4 shrink-0 text-red-600"
            aria-hidden="true"
          />
          <span>{errorMessage}</span>
        </div>
      )}

      <form onSubmit={handleImportSigaa} className="space-y-6">
        <div className="space-y-4 rounded-2xl border border-notebook-rule bg-white/70 p-5 shadow-xs">
          <div className="space-y-2">
            <span className="block text-sm font-semibold text-notebook-ink">
              Bacharelado Interdisciplinar (BI)
            </span>
            <div className="grid grid-cols-2 gap-3">
              {(['BCT', 'BCH'] as const).map((degree) => {
                const isSelected = interdisciplinaryDegree === degree;
                const label =
                  degree === 'BCT'
                    ? 'BC&T — Ciência e Tecnologia'
                    : 'BC&H — Ciências e Humanidades';
                return (
                  <button
                    key={degree}
                    type="button"
                    onClick={() => handleInterdisciplinaryChange(degree)}
                    className={`rounded-xl border px-4 py-3 text-left text-sm font-medium transition-colors ${
                      isSelected
                        ? 'border-notebook-accent bg-notebook-accent/10 text-notebook-ink ring-1 ring-notebook-accent'
                        : 'border-notebook-rule bg-notebook-paper/60 text-notebook-graphite hover:bg-notebook-paper'
                    }`}
                  >
                    {label}
                  </button>
                );
              })}
            </div>
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-1.5">
              <label
                htmlFor="specific-degree"
                className="block text-sm font-semibold text-notebook-ink"
              >
                Curso Específico
              </label>
              <select
                id="specific-degree"
                value={specificDegree}
                onChange={(e) => setSpecificDegree(e.target.value)}
                className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2.5 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
              >
                {SPECIFIC_DEGREES[interdisciplinaryDegree].map((course) => (
                  <option key={course} value={course}>
                    {course}
                  </option>
                ))}
              </select>
            </div>

            <div className="space-y-1.5">
              <label
                htmlFor="current-quarter"
                className="block text-sm font-semibold text-notebook-ink"
              >
                Quadrimestre Atual
              </label>
              <select
                id="current-quarter"
                value={currentQuarter}
                onChange={(e) => setCurrentQuarter(e.target.value)}
                className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2.5 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
              >
                {QUARTERS.map((quarter) => (
                  <option key={quarter} value={quarter}>
                    {quarter}
                  </option>
                ))}
              </select>
            </div>
          </div>
        </div>

        <div className="space-y-4 rounded-2xl border border-notebook-rule bg-white/70 p-5 shadow-xs">
          <div className="space-y-1">
            <h2 className="text-base font-semibold text-notebook-ink">
              Importar Histórico Escolar do SIGAA
            </h2>
            <p className="text-xs text-notebook-graphite">
              Envie o PDF ou TXT do seu histórico para preencher suas matérias e
              integralização automaticamente.
            </p>
          </div>

          <label
            htmlFor="sigaa-file"
            className="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-xl border-2 border-dashed border-notebook-rule bg-notebook-paper/60 px-4 py-6 text-center transition-colors hover:border-notebook-accent hover:bg-notebook-paper"
          >
            <FileUp
              className="h-7 w-7 text-notebook-accent"
              aria-hidden="true"
            />
            <span className="text-sm font-medium text-notebook-ink">
              {selectedFile
                ? selectedFile.name
                : 'Clique para selecionar o Histórico SIGAA (.pdf ou .txt)'}
            </span>
            <input
              id="sigaa-file"
              type="file"
              accept=".pdf,.txt"
              onChange={handleFileChange}
              className="sr-only"
            />
          </label>

          <div className="flex items-start gap-2 rounded-lg border border-emerald-200 bg-emerald-50/80 px-3.5 py-2.5 text-xs text-emerald-900">
            <ShieldCheck
              className="mt-0.5 h-4 w-4 shrink-0 text-emerald-700"
              aria-hidden="true"
            />
            <span>
              <strong>Privacidade (LGPD):</strong> RG, CPF e matrícula são
              descartados automaticamente durante o processamento.
            </span>
          </div>

          <div className="flex flex-col gap-3 pt-1 sm:flex-row sm:items-center">
            <button
              type="submit"
              disabled={isSubmitting || !selectedFile}
              className="inline-flex flex-1 items-center justify-center gap-2 rounded-xl bg-notebook-accent px-5 py-3 text-sm font-semibold text-white transition-opacity hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-50"
            >
              {importSigaaMutation.isPending ? (
                <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
              ) : (
                <FileUp className="h-4 w-4" aria-hidden="true" />
              )}
              Montar Grade com Histórico SIGAA
            </button>

            <button
              type="button"
              onClick={handleManualSetup}
              disabled={isSubmitting}
              className="inline-flex items-center justify-center gap-2 rounded-xl border border-notebook-rule bg-white px-5 py-3 text-sm font-semibold text-notebook-ink transition-colors hover:bg-notebook-paper disabled:cursor-not-allowed disabled:opacity-50"
            >
              {createManualMutation.isPending ? (
                <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
              ) : (
                <BookOpenCheck className="h-4 w-4" aria-hidden="true" />
              )}
              Selecionar disciplinas manualmente
            </button>
          </div>
        </div>
      </form>
    </section>
  );
}
