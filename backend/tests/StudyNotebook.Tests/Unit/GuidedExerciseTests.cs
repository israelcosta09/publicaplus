using PublicaPlus.SharedKernel.Domain.Identity;
using PublicaPlus.StudyNotebook.Service.Domain.GuidedExercises;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic;
using PublicaPlus.StudyNotebook.Service.Semantic.OcrDiagnostic.Models;
using Xunit;

namespace PublicaPlus.StudyNotebook.Tests.Unit;

public sealed class GuidedExerciseTests
{
    [Fact]
    public void Constructor_ShouldNormalizeFieldsAndApplyDefaults()
    {
        var id = GuidedExerciseId.New();
        var studentId = StudentId.New();

        var exercise = new GuidedExercise(
            id,
            studentId,
            "  bcm0504  ",
            "  Teorema Fundamental do Calculo  ",
            "  Calcule a integral definida de x^2 no intervalo [0, 3].  ",
            expectedKeySteps: "   ",
            studentAnswerText: "   ",
            ocrImageBase64: "   ",
            diagnosticFeedback: "   ",
            masteryStatus: null,
            updatedAt: default);

        Assert.Equal(id, exercise.Id);
        Assert.Equal(studentId, exercise.StudentId);
        Assert.Equal("BCM0504", exercise.CourseCode);
        Assert.Equal("Teorema Fundamental do Calculo", exercise.ConceptTitle);
        Assert.Equal("Calcule a integral definida de x^2 no intervalo [0, 3].", exercise.Prompt);
        Assert.Equal(string.Empty, exercise.ExpectedKeySteps);
        Assert.Null(exercise.StudentAnswerText);
        Assert.Null(exercise.OcrImageBase64);
        Assert.Null(exercise.DiagnosticFeedback);
        Assert.Equal("PENDING", exercise.MasteryStatus);
        Assert.NotEqual(default, exercise.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenCourseCodeIsEmptyOrWhitespace(string invalidCourseCode)
    {
        var exception = Assert.Throws<ArgumentException>(() => new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            invalidCourseCode,
            "Derivadas Parciais",
            "Determine o gradiente de f(x, y) = x^2 + y^2.",
            null,
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow));

        Assert.Equal("courseCode", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenConceptTitleIsEmptyOrWhitespace(string invalidConceptTitle)
    {
        var exception = Assert.Throws<ArgumentException>(() => new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCJ0204",
            invalidConceptTitle,
            "Desenhe o diagrama de corpo livre de um bloco em plano inclinado.",
            null,
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow));

        Assert.Equal("conceptTitle", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ShouldThrowWhenPromptIsEmptyOrWhitespace(string invalidPrompt)
    {
        var exception = Assert.Throws<ArgumentException>(() => new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCJ0204",
            "Leis de Newton",
            invalidPrompt,
            null,
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow));

        Assert.Equal("prompt", exception.ParamName);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenMasteryStatusIsInvalid()
    {
        var exception = Assert.Throws<ArgumentException>(() => new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCM0504",
            "Integrais",
            "Calcule a integral de sen(x).",
            null,
            null,
            null,
            null,
            "COMPLETED",
            DateTimeOffset.UtcNow));

        Assert.Equal("masteryStatus", exception.ParamName);
    }

    [Fact]
    public void ApplyDiagnostic_ShouldTransitionStatusAndNormalizeFields()
    {
        var initialTime = DateTimeOffset.UtcNow.AddMinutes(-10);
        var exercise = new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCM0504",
            "Regra da Cadeia",
            "Derive f(x) = sen(3x^2).",
            "identificar funcao composta; aplicar derivada externa; multiplicar pela derivada interna",
            null,
            null,
            null,
            "PENDING",
            initialTime);

        exercise.ApplyDiagnostic(
            "  Apliquei a derivada externa cos(3x^2).  ",
            "   ",
            "  Pontos fortes: derivada externa correta.  ",
            "  partial  ");

        Assert.Equal("Apliquei a derivada externa cos(3x^2).", exercise.StudentAnswerText);
        Assert.Null(exercise.OcrImageBase64);
        Assert.Equal("Pontos fortes: derivada externa correta.", exercise.DiagnosticFeedback);
        Assert.Equal("PARTIAL", exercise.MasteryStatus);
        Assert.True(exercise.UpdatedAt >= initialTime);

        exercise.ApplyDiagnostic(
            "Identifiquei a funcao composta, apliquei a derivada externa cos(3x^2) e multipliquei pela derivada interna 6x.",
            "  data:image/png;base64,iVBORw0KGgo=  ",
            "Excelente resolucao completa.",
            "mastered");

        Assert.Equal("data:image/png;base64,iVBORw0KGgo=", exercise.OcrImageBase64);
        Assert.Equal("MASTERED", exercise.MasteryStatus);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApplyDiagnostic_ShouldThrowWhenFeedbackIsEmptyOrWhitespace(string invalidFeedback)
    {
        var exercise = new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCM0504",
            "Limites",
            "Calcule lim x->0 sen(x)/x.",
            null,
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow);

        var exception = Assert.Throws<ArgumentException>(() => exercise.ApplyDiagnostic(
            "limite fundamental = 1",
            null,
            invalidFeedback,
            "MASTERED"));

        Assert.Equal("diagnosticFeedback", exception.ParamName);
    }

    [Fact]
    public void ApplyDiagnostic_ShouldThrowWhenMasteryStatusIsInvalid()
    {
        var exercise = new GuidedExercise(
            GuidedExerciseId.New(),
            StudentId.New(),
            "BCM0504",
            "Limites",
            "Calcule lim x->0 sen(x)/x.",
            null,
            null,
            null,
            null,
            "PENDING",
            DateTimeOffset.UtcNow);

        var exception = Assert.Throws<ArgumentException>(() => exercise.ApplyDiagnostic(
            "limite fundamental = 1",
            null,
            "Feedback valido.",
            "UNKNOWN"));

        Assert.Equal("masteryStatus", exception.ParamName);
    }

    [Fact]
    public void GuidedExerciseId_ShouldValidateAndParseGuids()
    {
        var rawGuid = Guid.NewGuid();
        var id = GuidedExerciseId.From(rawGuid);

        Assert.Equal(rawGuid, id.Value);
        Assert.Equal(rawGuid.ToString(), id.ToString());
        Assert.True(GuidedExerciseId.TryParse(rawGuid.ToString(), out var parsed));
        Assert.Equal(id, parsed);

        Assert.False(GuidedExerciseId.TryParse(Guid.Empty.ToString(), out _));
        Assert.False(GuidedExerciseId.TryParse("invalid-guid", out _));
        Assert.Throws<ArgumentException>(() => GuidedExerciseId.From(Guid.Empty));
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldReturnPendingWhenNoTextOrImageProvided()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Integrais Definidas",
            "Calcule a integral de x^2 de 0 a 3.",
            "encontrar primitiva; aplicar limites de integracao",
            StudentAnswerText: "   ",
            OcrImageBase64: null);

        var result = evaluator.Evaluate(input);

        Assert.Equal("PENDING", result.MasteryStatus);
        Assert.NotEmpty(result.Strengths);
        Assert.Contains("Nenhuma resolução", result.ConceptualGap);
        Assert.Contains("Pontos fortes:", result.FormattedFeedback);
        Assert.Contains("Lacuna conceitual:", result.FormattedFeedback);
        Assert.Contains("Próxima dica:", result.FormattedFeedback);
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldReturnPartialForShortAnswerWithoutExpectedSteps()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var input = new OcrDiagnosticInput(
            "BCJ0204",
            "Segunda Lei de Newton",
            "Calcule a aceleracao de um bloco de 2 kg sob forca resultante de 10 N.",
            ExpectedKeySteps: string.Empty,
            StudentAnswerText: "a = 5 m/s^2",
            OcrImageBase64: null);

        var result = evaluator.Evaluate(input);

        Assert.Equal("PARTIAL", result.MasteryStatus);
        Assert.Contains("curta", result.ConceptualGap, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Segunda Lei de Newton", result.NextHint);
        Assert.Contains("Pontos fortes:", result.FormattedFeedback);
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldReturnMasteredForRichStepByStepAnswerWithoutExpectedSteps()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var richAnswer =
            "Primeiro identifico os dados: massa m = 2 kg e forca resultante F = 10 N. " +
            "Aplicando a Segunda Lei de Newton (F = m * a), isolo a aceleracao: a = F / m = 10 / 2 = 5 m/s^2.";

        var input = new OcrDiagnosticInput(
            "BCJ0204",
            "Segunda Lei de Newton",
            "Calcule a aceleracao de um bloco de 2 kg sob forca resultante de 10 N.",
            ExpectedKeySteps: string.Empty,
            StudentAnswerText: richAnswer,
            OcrImageBase64: null);

        var result = evaluator.Evaluate(input);

        Assert.Equal("MASTERED", result.MasteryStatus);
        Assert.Contains("Nenhuma lacuna crítica", result.ConceptualGap);
        Assert.Contains("Pontos fortes:", result.FormattedFeedback);
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldReturnMasteredWhenExpectedStepsCoverageMeetsThreshold()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Integrais Definidas",
            "Calcule a integral de x^2 de 0 a 3.",
            ExpectedKeySteps: "encontrar primitiva; aplicar limites; simplificar resultado",
            StudentAnswerText: "Primeiro vou encontrar primitiva x^3/3, depois aplicar limites de 0 a 3 e simplificar resultado para 9.",
            OcrImageBase64: null);

        var result = evaluator.Evaluate(input);

        Assert.Equal("MASTERED", result.MasteryStatus);
        Assert.Contains(result.Strengths, s => s.Contains("Passos-chave identificados corretamente"));
        Assert.Contains("Nenhuma lacuna conceitual crítica", result.ConceptualGap);
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldReturnPartialWhenExpectedStepsAreMissing()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var input = new OcrDiagnosticInput(
            "BCM0504",
            "Integrais Definidas",
            "Calcule a integral de x^2 de 0 a 3.",
            ExpectedKeySteps: "encontrar primitiva; aplicar limites; simplificar resultado",
            StudentAnswerText: "Comecei tentando encontrar primitiva x^3/3.",
            OcrImageBase64: null);

        var result = evaluator.Evaluate(input);

        Assert.Equal("PARTIAL", result.MasteryStatus);
        Assert.Contains("aplicar limites", result.ConceptualGap);
        Assert.Contains("Revise o passo 'aplicar limites'", result.NextHint);
    }

    [Fact]
    public void OcrDiagnosticEvaluator_ShouldHandleImageOnlySubmissionAsPartialWithOcrStrength()
    {
        var evaluator = new OcrDiagnosticEvaluator();
        var input = new OcrDiagnosticInput(
            "BCN0402",
            "Transformada de Laplace",
            "Resolva a EDO usando Transformada de Laplace.",
            ExpectedKeySteps: string.Empty,
            StudentAnswerText: null,
            OcrImageBase64: "data:image/jpeg;base64,/9j/4AAQSkZJRgABAQAAAQABAAD/");

        var result = evaluator.Evaluate(input);

        Assert.Equal("PARTIAL", result.MasteryStatus);
        Assert.Contains(result.Strengths, s => s.Contains("Imagem manuscrita recebida para leitura OCR multimodal"));
        Assert.Contains("modo offline/determinístico", result.ConceptualGap);
        Assert.Contains("Transformada de Laplace", result.NextHint);
    }
}
