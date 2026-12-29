using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Net.Http.Headers;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class EntidadeInputFormatter : TextInputFormatter
{
    public static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public EntidadeInputFormatter()
    {
        SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse("application/json"));
        SupportedEncodings.Add(Encoding.UTF8);
        SupportedEncodings.Add(Encoding.Unicode);
    }

    protected override bool CanReadType(Type type) => type.IsClass && type != typeof(string);

    public override async Task<InputFormatterResult> ReadRequestBodyAsync(
        InputFormatterContext context,
        Encoding encoding)
    {
        var httpContext = context.HttpContext;
        var metodo = httpContext.Request.Method;

        using var documento = await JsonDocument.ParseAsync(
            httpContext.Request.Body,
            cancellationToken: httpContext.RequestAborted);

        if (HttpMethods.IsPost(metodo) && ContemPropriedadeId(documento.RootElement))
        {
            context.ModelState.AddModelError("id", "Requisições POST não devem informar 'id' no corpo.");
            return await InputFormatterResult.FailureAsync();
        }

        if (HttpMethods.IsPut(metodo) && ContemPropriedadeId(documento.RootElement))
        {
            context.ModelState.AddModelError("id", "Requisições PUT devem informar 'id' apenas na rota, nunca no corpo.");
            return await InputFormatterResult.FailureAsync();
        }

        var entidade = documento.RootElement.Deserialize(context.ModelType, OpcoesJson);
        if (entidade is null)
        {
            context.ModelState.AddModelError(string.Empty, "Corpo da requisição inválido ou vazio.");
            return await InputFormatterResult.FailureAsync();
        }

        var erros = ValidarEntidade(entidade);
        if (erros.Count > 0)
        {
            foreach (var erro in erros)
            {
                var membro = erro.MemberNames.FirstOrDefault() ?? string.Empty;
                context.ModelState.AddModelError(membro, erro.ErrorMessage ?? "Erro de validação.");
            }

            return await InputFormatterResult.FailureAsync();
        }

        return await InputFormatterResult.SuccessAsync(entidade);
    }

    public static async Task<(TEntidade? Entidade, Dictionary<string, string[]> Erros)> LerEValidarAsync<TEntidade>(
        HttpRequest requisicao,
        CancellationToken cancellationToken = default)
        where TEntidade : class
    {
        var erros = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        using var documento = await JsonDocument.ParseAsync(
            requisicao.Body,
            cancellationToken: cancellationToken);

        if (HttpMethods.IsPost(requisicao.Method) && ContemPropriedadeId(documento.RootElement))
        {
            erros["id"] = ["Requisições POST não devem informar 'id' no corpo."];
            return (null, erros);
        }

        if (HttpMethods.IsPut(requisicao.Method) && ContemPropriedadeId(documento.RootElement))
        {
            erros["id"] = ["Requisições PUT devem informar 'id' apenas na rota, nunca no corpo."];
            return (null, erros);
        }

        var entidade = documento.RootElement.Deserialize<TEntidade>(OpcoesJson);
        if (entidade is null)
        {
            erros["corpo"] = ["Corpo da requisição inválido ou vazio."];
            return (null, erros);
        }

        var resultados = ValidarEntidade(entidade);
        foreach (var grupo in resultados.GroupBy(r => r.MemberNames.FirstOrDefault() ?? "entidade"))
        {
            erros[grupo.Key] = grupo
                .Select(r => r.ErrorMessage ?? "Valor inválido.")
                .ToArray();
        }

        return erros.Count > 0 ? (null, erros) : (entidade, erros);
    }

    public static bool ContemPropriedadeId(JsonElement elemento)
    {
        if (elemento.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var propriedade in elemento.EnumerateObject())
        {
            if (string.Equals(propriedade.Name, "id", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static List<ValidationResult> ValidarEntidade(object entidade)
    {
        var resultados = new List<ValidationResult>();
        var contexto = new ValidationContext(entidade);
        Validator.TryValidateObject(entidade, contexto, resultados, validateAllProperties: true);
        return resultados;
    }
}
