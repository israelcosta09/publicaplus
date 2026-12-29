using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Net.Http.Headers;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class EntidadeOutputFormatter : TextOutputFormatter
{
    public static readonly JsonSerializerOptions OpcoesJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public EntidadeOutputFormatter()
    {
        SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse("application/json"));
        SupportedEncodings.Add(Encoding.UTF8);
        SupportedEncodings.Add(Encoding.Unicode);
    }

    protected override bool CanWriteType(Type? type) => type is not null && type != typeof(string);

    public override async Task WriteResponseBodyAsync(
        OutputFormatterWriteContext context,
        Encoding selectedEncoding)
    {
        var json = JsonSerializer.Serialize(context.Object, context.ObjectType ?? typeof(object), OpcoesJson);
        await context.HttpContext.Response.WriteAsync(json, selectedEncoding);
    }

    public static IResult SerializarOk<TEntidade>(TEntidade entidade)
        => Results.Json(entidade, OpcoesJson, statusCode: StatusCodes.Status200OK);

    public static IResult SerializarCriado<TEntidade>(string localizacao, TEntidade entidade)
        => Results.Created(localizacao, entidade);
}
