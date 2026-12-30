import { useMemo, useState, type FormEvent } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import {
  AlertTriangle,
  ArrowRight,
  BookOpen,
  Brain,
  CheckCircle2,
  Clock,
  GitBranch,
  Network,
  Plus,
  Trash2,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  MASTERY_STATUS_LABELS,
  type MasteryStatus,
  type MindMapNodeEntity,
} from '@modules/review-reminders/entities/MindMapNodeEntity';
import {
  useCreateMindMapNode,
  useDeleteMindMapNode,
  useMindMapNodes,
  useUpdateMindMapNode,
} from '@modules/review-reminders/ui/queries/useMindMapAndExamReview';

const MASTERY_GROUPS: {
  status: MasteryStatus;
  title: string;
  subtitle: string;
  containerClass: string;
  headerClass: string;
  icon: typeof AlertTriangle;
}[] = [
  {
    status: 'GAP',
    title: 'Lacunas',
    subtitle: 'Conceitos prioritários para revisão antes da prova.',
    containerClass: 'border-red-200 bg-red-50/40',
    headerClass: 'text-red-700',
    icon: AlertTriangle,
  },
  {
    status: 'IN_PROGRESS',
    title: 'Em Progresso',
    subtitle: 'Conceitos em estudo ou aguardando validação Feynman.',
    containerClass: 'border-amber-200 bg-amber-50/40',
    headerClass: 'text-amber-800',
    icon: Clock,
  },
  {
    status: 'SOLID',
    title: 'Consolidados',
    subtitle: 'Conceitos dominados e conectados ao mapa da disciplina.',
    containerClass: 'border-emerald-200 bg-emerald-50/40',
    headerClass: 'text-emerald-700',
    icon: CheckCircle2,
  },
];

const MASTERY_OPTIONS: MasteryStatus[] = ['GAP', 'IN_PROGRESS', 'SOLID'];

export function MindMapPage() {
  const navigate = useNavigate();
  const [courseFilter, setCourseFilter] = useState('');
  const [courseCode, setCourseCode] = useState('BCN0402');
  const [conceptTitle, setConceptTitle] = useState('');
  const [masteryStatus, setMasteryStatus] = useState<MasteryStatus>('IN_PROGRESS');
  const [parentNodeId, setParentNodeId] = useState('');
  const [notes, setNotes] = useState('');

  const { data: nodes = [], isLoading } = useMindMapNodes(courseFilter || undefined);
  const createMutation = useCreateMindMapNode();
  const updateMutation = useUpdateMindMapNode();
  const deleteMutation = useDeleteMindMapNode();

  const nodeTitleById = useMemo(() => {
    const map = new Map<string, string>();
    for (const node of nodes) {
      map.set(node.id, node.conceptTitle);
    }
    return map;
  }, [nodes]);

  const groupedNodes = useMemo(() => {
    return {
      GAP: nodes.filter((node) => node.isGap()),
      IN_PROGRESS: nodes.filter((node) => node.isInProgress()),
      SOLID: nodes.filter((node) => node.isSolid()),
    };
  }, [nodes]);

  function handleCreateNode(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedCourse = courseCode.trim();
    const trimmedConcept = conceptTitle.trim();
    if (!trimmedCourse || !trimmedConcept) return;

    createMutation.mutate(
      {
        courseCode: trimmedCourse,
        conceptTitle: trimmedConcept,
        parentNodeId: parentNodeId || null,
        masteryStatus,
        notes: notes.trim() || null,
      },
      {
        onSuccess: () => {
          setConceptTitle('');
          setParentNodeId('');
          setNotes('');
        },
      }
    );
  }

  function handleChangeMastery(node: MindMapNodeEntity, nextStatus: MasteryStatus) {
    if (node.masteryStatus === nextStatus) return;
    updateMutation.mutate({
      id: node.id,
      payload: {
        courseCode: node.courseCode,
        conceptTitle: node.conceptTitle,
        parentNodeId: node.parentNodeId,
        masteryStatus: nextStatus,
        notes: node.notes,
      },
    });
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-100 text-notebook-accent">
            <Network className="h-5 w-5" aria-hidden="true" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-notebook-ink">
              Mapa Mental Dinâmico
            </h1>
            <p className="text-sm text-notebook-graphite">
              Organize os conceitos por disciplina e acompanhe seu nível de domínio.
            </p>
          </div>
        </div>

        <Button
          variant="primary"
          icon={ArrowRight}
          onClick={() => void navigate({ to: '/exam-review' as never })}
        >
          Modo Revisão de Prova
        </Button>
      </header>

      <div className="grid gap-4 rounded-xl border border-notebook-rule bg-white/85 p-5 shadow-sm lg:grid-cols-12">
        <div className="space-y-1.5 lg:col-span-4">
          <label
            htmlFor="mindmap-course-filter"
            className="block text-xs font-semibold uppercase tracking-wide text-notebook-graphite"
          >
            Filtrar por Disciplina
          </label>
          <input
            id="mindmap-course-filter"
            type="text"
            value={courseFilter}
            onChange={(event) => setCourseFilter(event.target.value)}
            placeholder="Ex.: BCN0402, FUV, GA..."
            className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
          />
          <p className="text-xs text-notebook-graphite">
            Deixe vazio para visualizar todos os conceitos cadastrados.
          </p>
        </div>

        <div className="grid grid-cols-3 gap-3 lg:col-span-8">
          <div className="rounded-lg border border-red-200 bg-red-50/70 p-3">
            <p className="text-xs font-medium text-red-700">Lacunas</p>
            <p className="mt-1 text-2xl font-bold text-red-800">
              {groupedNodes.GAP.length}
            </p>
          </div>
          <div className="rounded-lg border border-amber-200 bg-amber-50/70 p-3">
            <p className="text-xs font-medium text-amber-800">Em Progresso</p>
            <p className="mt-1 text-2xl font-bold text-amber-900">
              {groupedNodes.IN_PROGRESS.length}
            </p>
          </div>
          <div className="rounded-lg border border-emerald-200 bg-emerald-50/70 p-3">
            <p className="text-xs font-medium text-emerald-700">Consolidados</p>
            <p className="mt-1 text-2xl font-bold text-emerald-800">
              {groupedNodes.SOLID.length}
            </p>
          </div>
        </div>
      </div>

      <form
        onSubmit={handleCreateNode}
        className="space-y-4 rounded-xl border border-notebook-rule bg-white/90 p-5 shadow-sm"
      >
        <h2 className="text-base font-semibold text-notebook-ink">
          Adicionar Conceito ao Mapa
        </h2>

        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
          <div className="space-y-1">
            <label
              htmlFor="mindmap-course-code"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Código da Disciplina
            </label>
            <input
              id="mindmap-course-code"
              type="text"
              required
              value={courseCode}
              onChange={(event) => setCourseCode(event.target.value)}
              placeholder="Ex.: BCN0402"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <div className="space-y-1">
            <label
              htmlFor="mindmap-concept-title"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Conceito
            </label>
            <input
              id="mindmap-concept-title"
              type="text"
              required
              value={conceptTitle}
              onChange={(event) => setConceptTitle(event.target.value)}
              placeholder="Ex.: Teorema Fundamental do Cálculo"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <div className="space-y-1">
            <label
              htmlFor="mindmap-mastery-status"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Domínio
            </label>
            <select
              id="mindmap-mastery-status"
              value={masteryStatus}
              onChange={(event) =>
                setMasteryStatus(event.target.value as MasteryStatus)
              }
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            >
              {MASTERY_OPTIONS.map((status) => (
                <option key={status} value={status}>
                  {MASTERY_STATUS_LABELS[status]}
                </option>
              ))}
            </select>
          </div>

          <div className="space-y-1">
            <label
              htmlFor="mindmap-parent-node"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Conceito Pai (opcional)
            </label>
            <select
              id="mindmap-parent-node"
              value={parentNodeId}
              onChange={(event) => setParentNodeId(event.target.value)}
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            >
              <option value="">Raiz da disciplina</option>
              {nodes.map((node) => (
                <option key={node.id} value={node.id}>
                  {node.courseCode} — {node.conceptTitle}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div className="flex flex-wrap items-end justify-between gap-4">
          <div className="min-w-[240px] flex-1 space-y-1">
            <label
              htmlFor="mindmap-notes"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Anotações rápidas (opcional)
            </label>
            <input
              id="mindmap-notes"
              type="text"
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
              placeholder="Fórmula-chave, dúvida específica ou página do caderno..."
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <Button
            type="submit"
            icon={Plus}
            disabled={createMutation.isPending}
          >
            {createMutation.isPending ? 'Adicionando...' : 'Adicionar Conceito'}
          </Button>
        </div>
      </form>

      {isLoading ? (
        <p className="text-sm text-notebook-graphite">
          Carregando mapa mental...
        </p>
      ) : nodes.length === 0 ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-notebook-rule bg-white/70 px-6 py-12 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-blue-50 text-notebook-accent">
            <Network className="h-6 w-6" aria-hidden="true" />
          </div>
          <h2 className="mt-3 text-base font-semibold text-notebook-ink">
            Nenhum conceito mapeado ainda
          </h2>
          <p className="mt-1 max-w-md text-sm text-notebook-graphite">
            Adicione os conceitos da disciplina acima para construir seu mapa
            mental e identificar lacunas antes das provas.
          </p>
        </div>
      ) : (
        <div className="grid gap-5 lg:grid-cols-3">
          {MASTERY_GROUPS.map((group) => {
            const Icon = group.icon;
            const items = groupedNodes[group.status];

            return (
              <div
                key={group.status}
                className={`space-y-3 rounded-xl border p-4 ${group.containerClass}`}
              >
                <div className="flex items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <Icon
                      className={`h-4 w-4 ${group.headerClass}`}
                      aria-hidden="true"
                    />
                    <h2 className={`text-sm font-bold ${group.headerClass}`}>
                      {group.title}
                    </h2>
                  </div>
                  <span className="rounded-full bg-white/80 px-2 py-0.5 text-xs font-semibold text-notebook-ink">
                    {items.length}
                  </span>
                </div>

                <p className="text-xs text-notebook-graphite">{group.subtitle}</p>

                {items.length === 0 ? (
                  <p className="rounded-lg border border-dashed border-notebook-rule bg-white/60 px-3 py-4 text-center text-xs text-notebook-graphite">
                    Nenhum conceito neste nível.
                  </p>
                ) : (
                  <div className="space-y-3">
                    {items.map((node) => {
                      const parentTitle = node.parentNodeId
                        ? nodeTitleById.get(node.parentNodeId)
                        : null;

                      return (
                        <article
                          key={node.id}
                          className="space-y-2.5 rounded-lg border border-notebook-rule bg-white/95 p-3.5 shadow-sm"
                        >
                          <div className="flex items-start justify-between gap-2">
                            <div>
                              <span className="text-[11px] font-semibold uppercase tracking-wide text-notebook-accent">
                                {node.courseCode}
                              </span>
                              <h3 className="text-sm font-semibold text-notebook-ink">
                                {node.conceptTitle}
                              </h3>
                            </div>
                            {node.renderMasteryBadge()}
                          </div>

                          {parentTitle && (
                            <p className="flex items-center gap-1.5 text-xs text-notebook-graphite">
                              <GitBranch
                                className="h-3.5 w-3.5 shrink-0 text-notebook-accent"
                                aria-hidden="true"
                              />
                              <span>Conectado a: {parentTitle}</span>
                            </p>
                          )}

                          {node.notes && (
                            <p className="text-xs text-notebook-graphite">
                              {node.notes}
                            </p>
                          )}

                          <div className="flex flex-wrap items-center justify-between gap-2 border-t border-slate-100 pt-2">
                            <div className="flex flex-wrap items-center gap-1">
                              {MASTERY_OPTIONS.map((statusOption) => (
                                <button
                                  key={statusOption}
                                  type="button"
                                  disabled={
                                    updateMutation.isPending ||
                                    node.masteryStatus === statusOption
                                  }
                                  onClick={() =>
                                    handleChangeMastery(node, statusOption)
                                  }
                                  className={`rounded-md border px-2 py-1 text-[11px] font-medium transition-colors ${
                                    node.masteryStatus === statusOption
                                      ? 'border-notebook-accent bg-notebook-accent text-white'
                                      : 'border-slate-200 bg-slate-50 text-notebook-graphite hover:bg-slate-100'
                                  }`}
                                >
                                  {MASTERY_STATUS_LABELS[statusOption]}
                                </button>
                              ))}
                            </div>

                            <div className="flex items-center gap-1.5">
                              <Link
                                to="/feynman"
                                className="inline-flex items-center gap-1 rounded-md border border-notebook-rule bg-notebook-paper/60 px-2 py-1 text-[11px] font-medium text-notebook-ink transition-colors hover:border-notebook-accent hover:text-notebook-accent"
                              >
                                <Brain className="h-3 w-3" aria-hidden="true" />
                                <span>Feynman</span>
                              </Link>
                              <Link
                                to="/notebook"
                                className="inline-flex items-center gap-1 rounded-md border border-notebook-rule bg-notebook-paper/60 px-2 py-1 text-[11px] font-medium text-notebook-ink transition-colors hover:border-notebook-accent hover:text-notebook-accent"
                              >
                                <BookOpen className="h-3 w-3" aria-hidden="true" />
                                <span>Caderno</span>
                              </Link>
                              <Button
                                variant="ghost"
                                size="sm"
                                icon={Trash2}
                                aria-label={`Remover conceito ${node.conceptTitle}`}
                                disabled={deleteMutation.isPending}
                                onClick={() => deleteMutation.mutate(node.id)}
                              />
                            </div>
                          </div>
                        </article>
                      );
                    })}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}
    </section>
  );
}
