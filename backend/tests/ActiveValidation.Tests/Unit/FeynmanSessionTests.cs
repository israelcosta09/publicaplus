using System.Text.Json;
using PublicaPlus.ActiveValidation.Service.Domain.Feynman;
using PublicaPlus.ActiveValidation.Service.Semantic.FeynmanEvaluation;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;
using Xunit;

namespace PublicaPlus.ActiveValidation.Tests.Unit;

public sealed class FeynmanSessionTests
{
    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndDeriveMasteryLevelWhenEmpty()
    {
        var sessionId = FeynmanSessionId.New();
        var studentId = StudentId.New();

        var session = new FeynmanSession(
            sessionId,
            studentId,
            "  bcm0504  ",
            "  Teorema Fundamental do Cálculo  ",
            "  Explicação inicial do estudante.  ",
            clarityScore: 85,
            masteryLevel: default,
            feedbackSummary: "  Bom resumo.  ",
            guidingQuestion: "  Qual o caso limite?  ",
            createdAt: default,
            updatedAt: default);

        Assert.Equal(sessionId, session.Id);
        Assert.Equal(studentId, session.StudentId);
        Assert.Equal("BCM0504", session.CourseCode);
        Assert.Equal("Teorema Fundamental do Cálculo", session.ConceptTitle);
        Assert.Equal("Explicação inicial do estudante.", session.StudentExplanation);
        Assert.Equal(85, session.ClarityScore);
        Assert.Equal(MasteryLevel.Mastered, session.MasteryLevel);
        Assert.Equal("Bom resumo.", session.FeedbackSummary);
        Assert.Equal("Qual o caso limite?", session.GuidingQuestion);
        Assert.NotEqual(default, session.CreatedAt);
        Assert.NotEqual(default, session.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenCourseCodeIsEmptyOrWhitespace(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new FeynmanSession(
            FeynmanSessionId.New(),
            StudentId.New(),
            invalidCourseCode,
            "Derivadas",
            studentExplanation: null,
            clarityScore: 0,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: default,
            updatedAt: default));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenConceptTitleIsEmptyOrWhitespace(string invalidConceptTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new FeynmanSession(
            FeynmanSessionId.New(),
            StudentId.New(),
            "BCM0504",
            invalidConceptTitle,
            studentExplanation: null,
            clarityScore: 0,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: default,
            updatedAt: default));

        Assert.Equal("conceptTitle", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_ShouldThrowWhenClarityScoreIsOutOfRange(int invalidScore)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new FeynmanSession(
            FeynmanSessionId.New(),
            StudentId.New(),
            "BCM0504",
            "Limites",
            studentExplanation: null,
            clarityScore: invalidScore,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: default,
            updatedAt: default));

        Assert.Equal("clarityScore", exception.ParamName);
    }

    [Fact]
    public void ApplyEvaluation_ShouldUpdateEvaluationFieldsAndTimestamp()
    {
        var initialTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        var session = new FeynmanSession(
            FeynmanSessionId.New(),
            StudentId.New(),
            "BCJ0204",
            "Segunda Lei de Newton",
            studentExplanation: null,
            clarityScore: 0,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: initialTime,
            updatedAt: initialTime);

        session.ApplyEvaluation(
            "  Força resultante é proporcional à aceleração.  ",
            clarityScore: 72,
            masteryLevel: MasteryLevel.Developing,
            feedbackSummary: "  Boa base lógica.  ",
            guidingQuestion: "  Como explicar com um exemplo do cotidiano?  ");

        Assert.Equal("Força resultante é proporcional à aceleração.", session.StudentExplanation);
        Assert.Equal(72, session.ClarityScore);
        Assert.Equal(MasteryLevel.Developing, session.MasteryLevel);
        Assert.Equal("Boa base lógica.", session.FeedbackSummary);
        Assert.Equal("Como explicar com um exemplo do cotidiano?", session.GuidingQuestion);
        Assert.True(session.UpdatedAt > initialTime);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApplyEvaluation_ShouldThrowWhenExplanationIsEmptyOrWhitespace(string invalidExplanation)
    {
        var session = CreateValidSession();

        var exception = Assert.Throws<ArgumentException>(() => session.ApplyEvaluation(
            invalidExplanation,
            clarityScore: 60,
            masteryLevel: MasteryLevel.Developing,
            feedbackSummary: "Feedback",
            guidingQuestion: "Question"));

        Assert.Equal("studentExplanation", exception.ParamName);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(105)]
    public void ApplyEvaluation_ShouldThrowWhenClarityScoreIsOutOfRange(int invalidScore)
    {
        var session = CreateValidSession();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => session.ApplyEvaluation(
            "Explicação válida para avaliação.",
            clarityScore: invalidScore,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: "Feedback",
            guidingQuestion: "Question"));

        Assert.Equal("clarityScore", exception.ParamName);
    }

    [Theory]
    [InlineData("needs_review", "NEEDS_REVIEW")]
    [InlineData("DEVELOPING", "DEVELOPING")]
    [InlineData(" mastered ", "MASTERED")]
    [InlineData(null, "NEEDS_REVIEW")]
    [InlineData("   ", "NEEDS_REVIEW")]
    public void MasteryLevelFrom_ShouldNormalizeValidOrEmptyValues(string? input, string expected)
    {
        var level = MasteryLevel.From(input);

        Assert.Equal(expected, level.Value);
    }

    [Fact]
    public void MasteryLevelFrom_ShouldThrowForUnknownValue()
    {
        Assert.Throws<ArgumentException>(() => MasteryLevel.From("EXPERT"));
    }

    [Theory]
    [InlineData(0, "NEEDS_REVIEW")]
    [InlineData(49, "NEEDS_REVIEW")]
    [InlineData(50, "DEVELOPING")]
    [InlineData(79, "DEVELOPING")]
    [InlineData(80, "MASTERED")]
    [InlineData(100, "MASTERED")]
    public void MasteryLevelFromClarityScore_ShouldMapThresholdsCorrectly(int score, string expected)
    {
        var level = MasteryLevel.FromClarityScore(score);

        Assert.Equal(expected, level.Value);
    }

    [Fact]
    public void FeynmanSessionId_ShouldValidateNonEmptyGuid()
    {
        Assert.Throws<ArgumentException>(() => FeynmanSessionId.From(Guid.Empty));
        Assert.False(FeynmanSessionId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(FeynmanSessionId.TryParse("not-a-guid", out _));

        var validGuid = Guid.NewGuid();
        Assert.True(FeynmanSessionId.TryParse(validGuid.ToString(), out var parsed));
        Assert.Equal(validGuid, parsed.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("curto")]
    public void FeynmanEvaluationSubmission_ShouldRejectEmptyOrTooShortExplanations(string invalidExplanation)
    {
        Assert.Throws<ArgumentException>(() => new FeynmanEvaluationSubmission(invalidExplanation));
    }

    [Fact]
    public void SingleValueObjectJsonConverter_ShouldSerializeAndDeserializeAsPureScalars()
    {
        var session = CreateValidSession();

        var json = JsonSerializer.Serialize(session, EntityOutputFormatter.JsonOptions);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("studentId").ValueKind);
        Assert.Equal("NEEDS_REVIEW", doc.RootElement.GetProperty("masteryLevel").GetString());
        Assert.Equal("BCM0504", doc.RootElement.GetProperty("courseCode").GetString());

        var deserialized = JsonSerializer.Deserialize<FeynmanSession>(json, EntityInputFormatter.JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(session.Id, deserialized.Id);
        Assert.Equal(session.StudentId, deserialized.StudentId);
        Assert.Equal(session.MasteryLevel, deserialized.MasteryLevel);
        Assert.Equal("BCM0504", deserialized.CourseCode);
    }

    [Fact]
    public void FeynmanEvaluator_ShouldReturnNeedsReviewForShortVagueExplanation()
    {
        var evaluator = new FeynmanEvaluator();

        var result = evaluator.Evaluate(
            "Recursão em Algoritmos",
            "É quando uma função chama ela mesma.");

        Assert.InRange(result.ClarityScore, 0, 49);
        Assert.Equal("NEEDS_REVIEW", result.MasteryLevel);
        Assert.Contains("Lacunas a refinar:", result.FeedbackSummary);
        Assert.Contains("Vamos simplificar", result.GuidingQuestion);
    }

    [Fact]
    public void FeynmanEvaluator_ShouldReturnDevelopingAndRequestAnalogyWhenMissingExamples()
    {
        var evaluator = new FeynmanEvaluator();

        var explanation =
            "A recursão em algoritmos resolve um problema grande dividindo-o em subproblemas menores. " +
            "Isso funciona porque cada chamada reduz o tamanho da entrada até atingir o caso base. " +
            "Portanto, a pilha de chamadas retorna os resultados parciais de forma ordenada.";

        var result = evaluator.Evaluate("Recursão em Algoritmos", explanation);

        Assert.InRange(result.ClarityScore, 50, 79);
        Assert.Equal("DEVELOPING", result.MasteryLevel);
        Assert.Contains("analogia", result.GuidingQuestion, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FeynmanEvaluator_ShouldReturnMasteredForRichStructuredExplanationWithExamples()
    {
        var evaluator = new FeynmanEvaluator();

        var explanation =
            "Primeiro, a recursão em algoritmos é uma técnica em que uma função chama a si mesma para resolver versões menores do mesmo problema. " +
            "Isso funciona porque todo problema recursivo possui um caso base que interrompe a repetição e um passo recursivo que aproxima a entrada desse limite. " +
            "Por exemplo, imagine abrir bonecas russas uma dentro da outra até encontrar a menor de todas e depois fechar cada uma na ordem inversa. " +
            "Além disso, na prática usamos esse raciocínio em árvores e ordenação, pois dividir a estrutura reduz a complexidade mental do código. " +
            "Em resumo, a recursão em algoritmos transforma problemas grandes em etapas simples e encadeadas.";

        var result = evaluator.Evaluate("Recursão em Algoritmos", explanation);

        Assert.InRange(result.ClarityScore, 80, 100);
        Assert.Equal("MASTERED", result.MasteryLevel);
        Assert.Contains("Pontos fortes:", result.FeedbackSummary);
        Assert.Contains("situação limite", result.GuidingQuestion, StringComparison.OrdinalIgnoreCase);
    }

    private static FeynmanSession CreateValidSession() =>
        new(
            FeynmanSessionId.New(),
            StudentId.New(),
            "BCM0504",
            "Teorema Fundamental do Cálculo",
            studentExplanation: null,
            clarityScore: 0,
            masteryLevel: MasteryLevel.NeedsReview,
            feedbackSummary: null,
            guidingQuestion: null,
            createdAt: DateTimeOffset.UtcNow,
            updatedAt: DateTimeOffset.UtcNow);
}
