# Diálogo Arquiteto × Especialista de Domínio

Fonte do especialista: `.agent/workflows/especialista-de-dominio.md` (o caminho `.agent/agents/especialista-de-dominio.agent.md` não existe; usei este arquivo). Citações usam `§` dessa base.

## Rodada 1 — Matrícula e formação
**P1. Como o aluno se relaciona com cursos?** R: Ingresso só no BI (BC&T); a Engenharia exige edital interno, e então há dois vínculos simultâneos com aproveitamento automático (§4).
**P2. Como medir progresso?** R: Por créditos T+P+E (exclui I), nunca por nº de disciplinas. Schema `T-P-E-I`; legado `T-P-I` vira E=0 (§5).
**P3. Metas?** R: 108 cr BC&T (84 obrigatórios + 24 complementares) + 202 cr EAERO = 310 cr (§10).
**P4. Coeficientes?** R: CR, CA e CP conforme §1; pesos A=4…F/O=0, E/T/I ignorados.
**P5. Transbordamento?** R: Excedente de Opção Limitada migra para Livres; Livres acima do teto não somam no CP (§5).
**P6. Realocação de grade?** R: §7 (gatilho Reprovada/Cancelada, primeiro quadrimestre ofertado, slot vazio ou deslocamento por prioridade, cadeia máx. 25, criação de novo quadrimestre, pilha de desfazer de 20, histórico).
**P7. Mínimo e teto de créditos por quadrimestre?** R: Teto típico 24–32 cr conforme coeficiente; mínimo **não definido** (§3, §11).

## Rodada 2 — Catálogo e disciplinas do aluno
**P8. Quem é dono do catálogo/PPC?** R: Seed global, somente leitura; o aluno instancia apenas progresso (status, notas, quadrimestre) (§9).
**P9. Os T-P-I de exemplo valem para o seed?** R: Não, são ilustrativos; o seed vem do catálogo oficial (§10).
**P10. PPCs completos disponíveis?** R: Não, aguardando envio (§11). **Pendência.**
**P11. Regra de teto de livres/limitadas por PPC/ano?** R: Não definido (§11). **Pendência.**

## Rodada 3 — Planos de ensino, listas e conceitos
**P12. Como entra o plano de ensino?** R: Busca automática por IA (PPC/ementa) ou upload do plano (PDF) (§9).
**P13. E as listas de exercícios?** R: Automáticas ou inseridas pelo aluno (§9).
**P14. Como definir conceitos?** R: O sistema sugere taxonomia a partir da ementa; o aluno valida, mescla ou renomeia; exercícios agrupados por conceito, em ordem (§9).
**P15. Versionamento?** R: Planos e listas versionados por período letivo (§9).

## Rodada 4 — Caderno, OCR, vídeos, mapa mental
**P16. Onde o aluno anota?** R: No canvas do sistema (stylus + texto/LaTeX), alvo Galaxy Tab S6; UI em formato caderno (§8).
**P17. OCR?** R: Obrigatório para matemática/manuscrito: ler passos, localizar a etapa errada após conferir o gabarito, dar feedback diagnóstico (§8).
**P18. Fluxo de estudo?** R: Plano → anotações → listas por conceito → revisão pré-prova com mapa mental e vídeos; aula/revisão (anotações + vídeo no minuto) antes dos exercícios (§8).
**P19. Vídeos?** R: Indexação aberta do YouTube; direitos autorais e privacidade ignorados no MVP (§9).
**P20. Mapa mental?** R: 1 dinâmico por disciplina, sob demanda, com tópicos da ementa + conceitos das listas/anotações/exercícios (§8).

## Rodada 5 — Lacunas confirmadas
- **P21. Regras do edital de opção de curso?** Não definido (§11).
- **P22. Faixas exatas de teto por CR/CA?** Não definido (§11).
- **P23. Escopo multi-universidade?** Somente UFABC nesta fase (cabeçalho).
- **P24. Autenticação, sincronização offline, política de armazenamento de manuscritos, política de IA/LLM:** não cobertos pela base. **Pendência.**
- **P25. Como o gabarito é obtido?** A base cita "conferir o gabarito" (§8) mas não define a origem. **Pendência.**
