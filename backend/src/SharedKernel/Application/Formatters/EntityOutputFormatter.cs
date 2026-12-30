using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Net.Http.Headers;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class EntityOutputFormatter : TextOutputFormatter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        Converters = { new SingleValueObjectJsonConverterFactory() }
    };

    public EntityOutputFormatter()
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
        var json = JsonSerializer.Serialize(context.Object, context.ObjectType ?? typeof(object), JsonOptions);
        await context.HttpContext.Response.WriteAsync(json, selectedEncoding);
    }

    public static IResult Ok<TEntity>(TEntity entity)
        => Results.Json(entity, JsonOptions, statusCode: StatusCodes.Status200OK);

    public static IResult Created<TEntity>(string location, TEntity entity)
        => Results.Created(location, entity);
}
