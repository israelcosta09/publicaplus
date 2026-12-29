using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Net.Http.Headers;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class EntityInputFormatter : TextInputFormatter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public EntityInputFormatter()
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
        var method = httpContext.Request.Method;

        using var document = await JsonDocument.ParseAsync(
            httpContext.Request.Body,
            cancellationToken: httpContext.RequestAborted);

        if (HttpMethods.IsPost(method) && ContainsIdProperty(document.RootElement))
        {
            context.ModelState.AddModelError("id", "POST requests must not include 'id' in the body.");
            return await InputFormatterResult.FailureAsync();
        }

        if (HttpMethods.IsPut(method) && ContainsIdProperty(document.RootElement))
        {
            context.ModelState.AddModelError("id", "PUT requests must provide 'id' only in the route, never in the body.");
            return await InputFormatterResult.FailureAsync();
        }

        var entity = document.RootElement.Deserialize(context.ModelType, JsonOptions);
        if (entity is null)
        {
            context.ModelState.AddModelError(string.Empty, "Invalid or empty request body.");
            return await InputFormatterResult.FailureAsync();
        }

        var errors = ValidateEntity(entity);
        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                var member = error.MemberNames.FirstOrDefault() ?? string.Empty;
                context.ModelState.AddModelError(member, error.ErrorMessage ?? "Validation error.");
            }

            return await InputFormatterResult.FailureAsync();
        }

        return await InputFormatterResult.SuccessAsync(entity);
    }

    public static async Task<(TEntity? Entity, Dictionary<string, string[]> Errors)> ReadAndValidateAsync<TEntity>(
        HttpRequest request,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        using var document = await JsonDocument.ParseAsync(
            request.Body,
            cancellationToken: cancellationToken);

        if (HttpMethods.IsPost(request.Method) && ContainsIdProperty(document.RootElement))
        {
            errors["id"] = ["POST requests must not include 'id' in the body."];
            return (null, errors);
        }

        if (HttpMethods.IsPut(request.Method) && ContainsIdProperty(document.RootElement))
        {
            errors["id"] = ["PUT requests must provide 'id' only in the route, never in the body."];
            return (null, errors);
        }

        var entity = document.RootElement.Deserialize<TEntity>(JsonOptions);
        if (entity is null)
        {
            errors["body"] = ["Invalid or empty request body."];
            return (null, errors);
        }

        var results = ValidateEntity(entity);
        foreach (var group in results.GroupBy(r => r.MemberNames.FirstOrDefault() ?? "entity"))
        {
            errors[group.Key] = group
                .Select(r => r.ErrorMessage ?? "Invalid value.")
                .ToArray();
        }

        return errors.Count > 0 ? (null, errors) : (entity, errors);
    }

    public static bool ContainsIdProperty(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static List<ValidationResult> ValidateEntity(object entity)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(entity);
        Validator.TryValidateObject(entity, context, results, validateAllProperties: true);
        return results;
    }
}
