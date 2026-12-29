import { useState } from 'react';
import { BookOpen, Brain, FileText, Network } from 'lucide-react';
import { CanvasCaderno } from '@modulos/estudo-caderno-diagnostico/ui/organismos/CanvasCaderno';

const ABAS_WORKSPACE = [
  { id: 'anotacoes', rotulo: 'Anotações & Vídeo', icone: BookOpen },
  { id: 'lista', rotulo: 'Lista Guiada & OCR', icone: FileText },
  { id: 'feynman', rotulo: 'Validação Feynman', icone: Brain },
  { id: 'mapa', rotulo: 'Mapa Mental', icone: Network },
] as const;

type AbaWorkspace = (typeof ABAS_WORKSPACE)[number]['id'];

export function PaginaCaderno() {
  const [abaAtiva, setAbaAtiva] = useState<AbaWorkspace>('anotacoes');

  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center gap-2 border-b border-caderno-pauta pb-3">
        {ABAS_WORKSPACE.map((aba) => {
          const Icone = aba.icone;
          const selecionada = aba.id === abaAtiva;
          return (
            <button
              key={aba.id}
              type="button"
              onClick={() => setAbaAtiva(aba.id)}
              className={`inline-flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                selecionada
                  ? 'bg-caderno-destaque text-white shadow-sm'
                  : 'bg-white/80 text-caderno-tinta hover:bg-slate-100 border border-caderno-pauta'
              }`}
            >
              <Icone className="h-4 w-4" aria-hidden="true" />
              {aba.rotulo}
            </button>
          );
        })}
      </div>

      <CanvasCaderno titulo="Cálculo I — Limites Fundamentais" />
    </section>
  );
}
