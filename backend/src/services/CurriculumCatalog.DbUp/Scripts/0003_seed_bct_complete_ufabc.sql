INSERT INTO catalog_courses (
    id,
    code__value,
    name,
    category__value,
    credits__theory,
    credits__practice,
    credits__extension,
    credits__individual,
    offered_q1,
    offered_q2,
    offered_q3,
    reallocation_priority,
    course_classifications,
    syllabus
)
VALUES
    ('10000000-0000-0000-0000-000000000101', 'BCS0001-15', 'Base Experimental das Ciencias Naturais', 'MANDATORY_BCT', 0, 3, 0, 2, true, true, true, 1, 'BC&T Mandatory', 'Metodo cientifico, incertezas de medicao, analise grafica e experimentos interdisciplinares de fisica, quimica e biologia.'),
    ('10000000-0000-0000-0000-000000000102', 'BIK0102-15', 'Estrutura da Materia', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 1, 'BC&T Mandatory', 'Modelos atomicos, ligacoes quimicas, estrutura molecular, interacoes intermoleculares e estados fisicos da materia.'),
    ('10000000-0000-0000-0000-000000000103', 'BIS0005-15', 'Bases Computacionais da Ciencia', 'MANDATORY_BCT', 0, 2, 0, 2, true, true, true, 1, 'BC&T Mandatory', 'Algoritmos basicos, manipulacao de dados cientificos, graficos e simulacoes numericas introdutorias.'),
    ('10000000-0000-0000-0000-000000000104', 'BCL0307-15', 'Transformacoes Quimicas', 'MANDATORY_BCT', 3, 2, 0, 6, true, true, true, 1, 'BC&T Mandatory', 'Estequiometria, termoquimica, cinetica quimica, equilibrio quimico, acido-base e eletroquimica.'),
    ('10000000-0000-0000-0000-000000000105', 'BIL0304-15', 'Evolucao e Diversificacao da Vida na Terra', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Origem da vida, selecao natural, genetica de populacoes, especiacao e sistematica filogenetica.'),
    ('10000000-0000-0000-0000-000000000106', 'BIR0004-15', 'Bases Epistemologicas da Ciencia Moderna', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Filosofia da ciencia, revolucao cientifica, empirismo, falseacionismo e paradigmas cientificos.'),
    ('10000000-0000-0000-0000-000000000107', 'BCL0306-15', 'Biodiversidade: Interacoes entre Organismos e Ambiente', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Ecologia de populacoes, comunidades e ecossistemas; ciclos biogeoquimicos e conservacao da biodiversidade.'),
    ('10000000-0000-0000-0000-000000000108', 'BCM0506-15', 'Comunicacao e Redes', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Sinais e sistemas de comunicacao, modulacao, protocolos de redes de computadores e arquitetura TCP/IP.'),
    ('10000000-0000-0000-0000-000000000109', 'BIN0406-15', 'Introducao a Probabilidade e a Estatistica', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Probabilidade condicional, variaveis aleatorias discretas e continuas, inferencia estatistica e testes de hipoteses.'),
    ('10000000-0000-0000-0000-000000000110', 'BIR0603-15', 'Ciencia, Tecnologia e Sociedade', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Relacoes entre desenvolvimento cientifico, inovacao tecnologica, etica e impactos socioambientais.'),
    ('10000000-0000-0000-0000-000000000111', 'BCK0103-15', 'Fisica Quantica', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Radiacao de corpo negro, efeito fotoeletrico, dualidade onda-particula, equacao de Schrodinger e principio da incerteza.'),
    ('10000000-0000-0000-0000-000000000112', 'BCL0308-15', 'Bioquimica: Estrutura, Propriedades e Funcoes de Biomoleculas', 'MANDATORY_BCT', 3, 2, 0, 6, true, true, true, 2, 'BC&T Mandatory', 'Aminoacidos, proteinas, enzimas, carboidratos, lipidios, acidos nucleicos e introducao ao metabolismo.'),
    ('10000000-0000-0000-0000-000000000113', 'BIQ0602-15', 'Estrutura e Dinamica Social', 'MANDATORY_BCT', 3, 0, 0, 4, true, true, true, 2, 'BC&T Mandatory', 'Teoria sociologica classica e contemporanea, estratificacao social, instituicoes e transformacoes sociais.'),
    ('10000000-0000-0000-0000-000000000114', 'BCS0002-15', 'Projeto Dirigido', 'MANDATORY_BCT', 0, 2, 0, 10, true, true, true, 2, 'BC&T Mandatory', 'Desenvolvimento de projeto cientifico ou tecnologico orientado por docente, com relatorio tecnico e apresentacao.')
ON CONFLICT (code__value) DO NOTHING;
