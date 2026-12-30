using System.Text.RegularExpressions;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

public sealed class SigaaTranscriptParser
{
    public static readonly Regex SensitiveDataPattern = new(
        @"(?i)\b(cpf|rg|matr[ií]cula|ra|data\s+de\s+nascimento|nascimento)\b[^\r\n]*|\b\d{3}\.\d{3}\.\d{3}-\d{2}\b|\b\d{2}\.\d{3}\.\d{3}-[0-9Xx]\b|\b\d{2}/\d{2}/\d{4}\b",
        RegexOptions.Compiled);

    public static readonly Regex CourseLinePattern = new(
        @"(?<quarter>\d{4}\.[1-3])?[^\r\n]*?(?<code>[A-Z]{3,4}\d{4}-\d{2})\s+(?<name>[^\r\n]+?)\s+(?:(?<grade>[ABCDFOT])\s+)?(?<outcome>APR|REPF|REP|CANC)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static readonly (string Code, string Name, CreditsTpei Credits)[] RecommendedBctCourses =
    [
        ("BCN0404-15", "Funcoes de Varias Variaveis", CreditsTpei.From(4, 0, 0, 4)),
        ("BCN0405-15", "Geometria Analitica", CreditsTpei.From(3, 0, 0, 3)),
        ("BCJ0204-15", "Fenomenos Mecanicos", CreditsTpei.From(4, 1, 0, 5)),
        ("BCN0407-15", "Algebra Linear", CreditsTpei.From(4, 0, 0, 4))
    ];

    public string StripPersonalData(string rawTranscriptText)
    {
        if (string.IsNullOrWhiteSpace(rawTranscriptText))
        {
            return string.Empty;
        }

        return SensitiveDataPattern.Replace(rawTranscriptText, string.Empty);
    }

    public DegreePlan ParseToDegreePlan(
        StudentId studentId,
        InterdisciplinaryDegree interdisciplinaryDegree,
        string specificDegree,
        AcademicQuarter currentQuarter,
        string rawTranscriptText)
    {
        var sanitizedText = StripPersonalData(rawTranscriptText);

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
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in CourseLinePattern.Matches(sanitizedText))
        {
            var code = CourseCode.From(match.Groups["code"].Value);
            var name = Regex.Replace(match.Groups["name"].Value.Trim(), @"\s{2,}", " ");
            var quarterRaw = match.Groups["quarter"].Success && !string.IsNullOrWhiteSpace(match.Groups["quarter"].Value)
                ? match.Groups["quarter"].Value
                : currentQuarter.Value;
            var quarter = AcademicQuarter.From(quarterRaw);

            var outcome = match.Groups["outcome"].Value.ToUpperInvariant();
            var status = outcome switch
            {
                "APR" => CourseStatus.Completed,
                "REP" or "REPF" => CourseStatus.Failed,
                "CANC" => CourseStatus.Cancelled,
                _ => CourseStatus.Planned
            };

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

            seenCodes.Add(code.Value);

            plan.AddCourse(
                code,
                string.IsNullOrWhiteSpace(name) ? code.Value : name,
                quarter,
                status,
                grade,
                CreditsTpei.From(4, 0, 0, 4));
        }

        foreach (var (code, name, credits) in RecommendedBctCourses)
        {
            if (completedCodes.Contains(code) || seenCodes.Contains(code))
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
