using System.Text.RegularExpressions;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

public sealed class SigaaTranscriptParser
{
    public static readonly Regex SensitiveDataPattern = new(
        @"(?i)(?:\b(?:n[º°]\s*do\s*)?(?:cpf|rg|matr[ií]cula|ra)\s*:?\s*[\d.\-Xx]+|\bdata\s+de\s+nascimento\s*:?\s*\d{2}/\d{2}/\d{4}|\b\d{3}\.\d{3}\.\d{3}-\d{2}\b|\b\d{2}\.\d{3}\.\d{3}-[0-9Xx]\b|\b\d{2}/\d{2}/\d{4}\b)",
        RegexOptions.Compiled);

    public static readonly Regex BrokenCourseCodePattern = new(
        @"(?:(?<prefix>[A-Z]{3,4}\d{1,4})\s*[\r\n]+\s*(?<suffix>\d{0,3}-\d{2})|(?<prefix>[A-Z]{3,4}\d{4}-)\s*[\r\n]+\s*(?<suffix>\d{2}))\b",
        RegexOptions.Compiled);

    public static readonly Regex CourseLinePattern = new(
        @"(?<quarter>\d{4}\.[1-3])?[^\r\n]*?(?<code>[A-Z]{3,4}\d{4}-\d{2})\s+(?<name>[^\r\n]+?)\s+(?:(?<grade>[ABCDFOT])\s+)?(?<outcome>APR|REPF|REP|CANC)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static readonly Regex SigaaPdfCoursePattern = new(
        @"(?<outcome>APR|REPF|REP|CANC)\s*(?<code>[A-Z]{3,4}\d{4}-\d{2})\s*(?:OBR|OL|LIV|ATC)?\s*(?:\d+\s+\d+\s+\d+\s+(?<grade>[ABCDFOT])\b)?",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static readonly Regex QuarterTokenPattern = new(
        @"\b(?<quarter>20\d{2}\.[1-3])\b",
        RegexOptions.Compiled);

    public static readonly Dictionary<string, (string Name, CreditsTpei Credits)> BctCourseCatalog = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BCS0001-15"] = ("Base Experimental das Ciencias Naturais", CreditsTpei.From(0, 3, 0, 2)),
        ["BCS0001-25"] = ("Base Experimental das Ciencias Naturais", CreditsTpei.From(0, 3, 0, 2)),
        ["BIK0102-15"] = ("Estrutura da Materia", CreditsTpei.From(3, 0, 0, 4)),
        ["BIS0003-15"] = ("Bases Matematicas", CreditsTpei.From(4, 0, 0, 5)),
        ["BIS0005-15"] = ("Bases Computacionais da Ciencia", CreditsTpei.From(0, 2, 0, 2)),
        ["BCJ0204-15"] = ("Fenomenos Mecanicos", CreditsTpei.From(4, 1, 0, 6)),
        ["BCM0504-15"] = ("Natureza da Informacao", CreditsTpei.From(3, 0, 0, 4)),
        ["BCN0402-15"] = ("Funcoes de Uma Variavel", CreditsTpei.From(4, 0, 0, 6)),
        ["BCN0404-15"] = ("Geometria Analitica", CreditsTpei.From(3, 0, 0, 6)),
        ["BCJ0205-15"] = ("Fenomenos Termicos", CreditsTpei.From(3, 1, 0, 4)),
        ["BCL0307-15"] = ("Transformacoes Quimicas", CreditsTpei.From(3, 2, 0, 6)),
        ["BCM0505-22"] = ("Processamento da Informacao", CreditsTpei.From(2, 2, 0, 4)),
        ["BCM0505-15"] = ("Processamento da Informacao", CreditsTpei.From(2, 2, 0, 4)),
        ["BCN0407-15"] = ("Funcoes de Varias Variaveis", CreditsTpei.From(4, 0, 0, 4)),
        ["BCJ0203-15"] = ("Fenomenos Eletromagneticos", CreditsTpei.From(4, 1, 0, 6)),
        ["BCN0405-15"] = ("Introducao as Equacoes Diferenciais Ordinarias", CreditsTpei.From(4, 0, 0, 4)),
        ["BIL0304-15"] = ("Evolucao e Diversificacao da Vida na Terra", CreditsTpei.From(3, 0, 0, 4)),
        ["BIQ0602-15"] = ("Estrutura e Dinamica Social", CreditsTpei.From(3, 0, 0, 4)),
        ["BIR0004-15"] = ("Bases Epistemologicas da Ciencia Moderna", CreditsTpei.From(3, 0, 0, 4)),
        ["BCL0306-15"] = ("Biodiversidade: Interacoes entre Organismos e Ambiente", CreditsTpei.From(3, 0, 0, 4)),
        ["BCM0506-15"] = ("Comunicacao e Redes", CreditsTpei.From(3, 0, 0, 4)),
        ["BIN0406-15"] = ("Introducao a Probabilidade e a Estatistica", CreditsTpei.From(3, 0, 0, 4)),
        ["BIR0603-15"] = ("Ciencia, Tecnologia e Sociedade", CreditsTpei.From(3, 0, 0, 4)),
        ["BCK0103-15"] = ("Fisica Quantica", CreditsTpei.From(3, 0, 0, 4)),
        ["BCL0308-15"] = ("Bioquimica: Estrutura, Propriedades e Funcoes de Biomoleculas", CreditsTpei.From(3, 2, 0, 6)),
        ["BCS0002-15"] = ("Projeto Dirigido", CreditsTpei.From(0, 2, 0, 10))
    };

    public static readonly (string Code, string Name, CreditsTpei Credits)[] RecommendedBctCourses =
    [
        ("BIS0003-15", "Bases Matematicas", CreditsTpei.From(4, 0, 0, 5)),
        ("BCN0404-15", "Geometria Analitica", CreditsTpei.From(3, 0, 0, 6)),
        ("BCL0306-15", "Biodiversidade: Interacoes entre Organismos e Ambiente", CreditsTpei.From(3, 0, 0, 4)),
        ("BCN0407-15", "Funcoes de Varias Variaveis", CreditsTpei.From(4, 0, 0, 4)),
        ("BIR0004-15", "Bases Epistemologicas da Ciencia Moderna (Eixo Humanidades 1)", CreditsTpei.From(3, 0, 0, 4))
    ];

    public string StripPersonalData(string rawTranscriptText)
    {
        if (string.IsNullOrWhiteSpace(rawTranscriptText))
        {
            return string.Empty;
        }

        return SensitiveDataPattern.Replace(rawTranscriptText, string.Empty);
    }

    public string NormalizeTranscriptText(string rawTranscriptText)
    {
        var sanitized = StripPersonalData(rawTranscriptText);
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            return string.Empty;
        }

        return BrokenCourseCodePattern.Replace(sanitized, "${prefix}${suffix}");
    }

    public DegreePlan ParseToDegreePlan(
        StudentId studentId,
        InterdisciplinaryDegree interdisciplinaryDegree,
        string specificDegree,
        AcademicQuarter currentQuarter,
        string rawTranscriptText)
    {
        var normalizedText = NormalizeTranscriptText(rawTranscriptText);

        var plan = new DegreePlan(
            DegreePlanId.New(),
            studentId,
            interdisciplinaryDegree,
            specificDegree,
            currentQuarter,
            OnboardingMode.SigaaPdf,
            DateTimeOffset.UtcNow,
            null,
            []);

        var completedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var coursesSectionStart = normalizedText.IndexOf(
            "Componentes Curriculares Cursados",
            StringComparison.OrdinalIgnoreCase);
        var coursesText = coursesSectionStart >= 0
            ? normalizedText[coursesSectionStart..]
            : normalizedText;

        var pdfMatches = SigaaPdfCoursePattern.Matches(coursesText);
        var fallbackHistoricalQuarter = currentQuarter.Previous();

        if (pdfMatches.Count > 0)
        {
            var lastMatchEnd = 0;
            AcademicQuarter? lastKnownQuarter = null;

            foreach (Match match in pdfMatches)
            {
                var code = CourseCode.From(match.Groups["code"].Value);
                var outcome = match.Groups["outcome"].Value.ToUpperInvariant();
                var status = outcome switch
                {
                    "APR" => CourseStatus.Completed,
                    "REP" or "REPF" => CourseStatus.Failed,
                    "CANC" => CourseStatus.Cancelled,
                    _ => CourseStatus.Planned
                };

                var precedingSlice = coursesText.Substring(lastMatchEnd, match.Index - lastMatchEnd);
                lastMatchEnd = match.Index + match.Length;

                var quarterMatches = QuarterTokenPattern.Matches(precedingSlice);
                if (quarterMatches.Count > 0)
                {
                    lastKnownQuarter = AcademicQuarter.From(quarterMatches[^1].Groups["quarter"].Value);
                }

                var quarter = lastKnownQuarter ?? fallbackHistoricalQuarter;
                if (status != CourseStatus.Planned && quarter.ToSortableNumber() >= currentQuarter.ToSortableNumber())
                {
                    quarter = fallbackHistoricalQuarter;
                }

                CourseGrade? grade = null;
                if (match.Groups["grade"].Success && !string.IsNullOrWhiteSpace(match.Groups["grade"].Value))
                {
                    var rawGrade = match.Groups["grade"].Value.ToUpperInvariant();
                    if (rawGrade is "A" or "B" or "C" or "D" or "F" or "O")
                    {
                        grade = CourseGrade.From(rawGrade);
                    }
                }

                if (status == CourseStatus.Completed)
                {
                    completedCodes.Add(code.Value);
                    if (code.Value.Equals("BCS0001-15", StringComparison.OrdinalIgnoreCase))
                    {
                        completedCodes.Add("BCS0001-25");
                    }
                }

                var (resolvedName, resolvedCredits) = BctCourseCatalog.TryGetValue(code.Value, out var catalogInfo)
                    ? catalogInfo
                    : (code.Value, CreditsTpei.From(4, 0, 0, 4));

                plan.AddCourse(
                    code,
                    resolvedName,
                    quarter,
                    status,
                    grade,
                    resolvedCredits);
            }
        }
        else
        {
            foreach (Match match in CourseLinePattern.Matches(normalizedText))
            {
                var code = CourseCode.From(match.Groups["code"].Value);
                var name = Regex.Replace(match.Groups["name"].Value.Trim(), @"\s{2,}", " ");
                var quarter = match.Groups["quarter"].Success && !string.IsNullOrWhiteSpace(match.Groups["quarter"].Value)
                    ? AcademicQuarter.From(match.Groups["quarter"].Value)
                    : fallbackHistoricalQuarter;

                var outcome = match.Groups["outcome"].Value.ToUpperInvariant();
                var status = outcome switch
                {
                    "APR" => CourseStatus.Completed,
                    "REP" or "REPF" => CourseStatus.Failed,
                    "CANC" => CourseStatus.Cancelled,
                    _ => CourseStatus.Planned
                };

                if (status != CourseStatus.Planned && quarter.ToSortableNumber() >= currentQuarter.ToSortableNumber())
                {
                    quarter = fallbackHistoricalQuarter;
                }

                CourseGrade? grade = null;
                if (match.Groups["grade"].Success && !string.IsNullOrWhiteSpace(match.Groups["grade"].Value))
                {
                    var rawGrade = match.Groups["grade"].Value.ToUpperInvariant();
                    if (rawGrade is "A" or "B" or "C" or "D" or "F" or "O")
                    {
                        grade = CourseGrade.From(rawGrade);
                    }
                }

                if (status == CourseStatus.Completed)
                {
                    completedCodes.Add(code.Value);
                }

                plan.AddCourse(
                    code,
                    string.IsNullOrWhiteSpace(name) ? code.Value : name,
                    quarter,
                    status,
                    grade,
                    CreditsTpei.From(4, 0, 0, 4));
            }
        }

        foreach (var (code, name, credits) in RecommendedBctCourses)
        {
            if (completedCodes.Contains(code))
            {
                continue;
            }

            plan.AddCourse(
                CourseCode.From(code),
                name,
                currentQuarter,
                CourseStatus.Planned,
                null,
                credits);
        }

        plan.CompleteOnboarding();
        return plan;
    }
}
