import { useState } from 'react';
import { BookOpen, Brain, FileText, Network } from 'lucide-react';
import { NotebookCanvas } from '@modules/study-notebook/ui/organisms/NotebookCanvas';

const WORKSPACE_TABS = [
  { id: 'notes', label: 'Anotações & Vídeo', icon: BookOpen },
  { id: 'list', label: 'Lista Guiada & OCR', icon: FileText },
  { id: 'feynman', label: 'Validação Feynman', icon: Brain },
  { id: 'mindmap', label: 'Mapa Mental', icon: Network },
] as const;

type WorkspaceTab = (typeof WORKSPACE_TABS)[number]['id'];

export function NotebookPage() {
  const [activeTab, setActiveTab] = useState<WorkspaceTab>('notes');

  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center gap-2 border-b border-notebook-rule pb-3">
        {WORKSPACE_TABS.map((tab) => {
          const Icon = tab.icon;
          const isSelected = tab.id === activeTab;
          return (
            <button
              key={tab.id}
              type="button"
              onClick={() => setActiveTab(tab.id)}
              className={`inline-flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                isSelected
                  ? 'bg-notebook-accent text-white shadow-sm'
                  : 'bg-white/80 text-notebook-ink hover:bg-slate-100 border border-notebook-rule'
              }`}
            >
              <Icon className="h-4 w-4" aria-hidden="true" />
              {tab.label}
            </button>
          );
        })}
      </div>

      <NotebookCanvas title="Cálculo I — Limites Fundamentais" />
    </section>
  );
}
