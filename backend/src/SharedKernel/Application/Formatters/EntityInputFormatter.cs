using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using PublicaPlus.SharedKernel.Application.Identity;
using PublicaPlus.SharedKernel.Domain.Attributes;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class EntityInputFormatter : TextInputFormatter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new SingleValueObjectJsonConverterFactory() }
    };

    public EntityInputFormatter()
    {
        SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse("application/json"));
        SupportedEncodings.Add(Encoding.UTF8);
        SupportedEncodings.Add(Encoding.Unicode);
    }

    public static bool IsDomainObject(Type type) =>
        type.IsDefined(typeof(AggregateRootAttribute), false) ||
        type.IsDefined(typeof(EntityAttribute), false) ||
        type.IsDefined(typeof(ValueObjectAttribute), false);

    public static bool IsIdentifiableDomainObject(Type type) =>
        type.IsDefined(typeof(AggregateRootAttribute), false) ||
        type.IsDefined(typeof(EntityAttribute), false);

    protected override bool CanReadType(Type type) => IsDomainObject(type);

    public override async Task<InputFormatterResult> ReadRequestBodyAsync(
        InputFormatterContext context,
        Encoding encoding)
    {
        var (entity, errors) = await ReadAndConstructAsync(
            context.ModelType,
            context.HttpContext,
            context.HttpContext.RequestAborted);

        if (entity is null || errors.Count > 0)
        {
            foreach (var (key, messages) in errors)
            {
                foreach (var message in messages)
                {
                    context.ModelState.AddModelError(key, message);
                }
            }

            return await InputFormatterResult.FailureAsync();
        }

        return await InputFormatterResult.SuccessAsync(entity);
    }

    public static async Task<(object? Entity, Dictionary<string, string[]> Errors)> ReadAndConstructAsync(
        Type targetType,
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (!IsDomainObject(targetType))
        {
            errors["type"] = [$"Type '{targetType.Name}' must be annotated with [AggregateRoot], [Entity], or [ValueObject]."];
            return (null, errors);
        }

        using var document = await JsonDocument.ParseAsync(
            httpContext.Request.Body,
            cancellationToken: cancellationToken);

        var method = httpContext.Request.Method;
        if (IsIdentifiableDomainObject(targetType) && ContainsIdProperty(document.RootElement))
        {
            var message = HttpMethods.IsPut(method)
                ? "PUT requests must provide 'id' only in the route, never in the body."
                : "POST requests must not include 'id' in the body.";
            errors["id"] = [message];
            return (null, errors);
        }

        object? entity;
        try
        {
            entity = document.RootElement.Deserialize(targetType, JsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            errors["body"] = [ex.Message];
            return (null, errors);
        }

        if (entity is null)
        {
            errors["body"] = ["Invalid or empty request body."];
            return (null, errors);
        }

        if (IsIdentifiableDomainObject(targetType))
        {
            PopulateIdentifier(entity, targetType, httpContext, errors);
            PopulateStudentIdentity(entity, targetType, httpContext);
        }

        var validationResults = ValidateEntity(entity);
        foreach (var group in validationResults.GroupBy(r => r.MemberNames.FirstOrDefault() ?? "entity"))
        {
            errors[group.Key] = group
                .Select(r => r.ErrorMessage ?? "Invalid value.")
                .ToArray();
        }

        return errors.Count > 0 ? (null, errors) : (entity, errors);
    }

    public static void PopulateIdentifier(
        object entity,
        Type targetType,
        HttpContext httpContext,
        Dictionary<string, string[]> errors)
    {
        var idProp = targetType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
        if (idProp is null || !idProp.CanWrite)
        {
            return;
        }

        if (HttpMethods.IsPut(httpContext.Request.Method))
        {
            var rawRouteId = httpContext.Request.RouteValues["id"]?.ToString();
            if (!Guid.TryParse(rawRouteId, out var parsedGuid))
            {
                errors["id"] = ["PUT requests require a valid 'id' route parameter."];
                return;
            }

            var fromMethod = idProp.PropertyType.GetMethod("From", BindingFlags.Public | BindingFlags.Static, [typeof(Guid)]);
            if (fromMethod is not null)
            {
                idProp.SetValue(entity, fromMethod.Invoke(null, [parsedGuid]));
            }
            return;
        }

        if (HttpMethods.IsPost(httpContext.Request.Method))
        {
            var newMethod = idProp.PropertyType.GetMethod("New", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes);
            if (newMethod is not null)
            {
                idProp.SetValue(entity, newMethod.Invoke(null, null));
            }
        }
    }

    public static void PopulateStudentIdentity(object entity, Type targetType, HttpContext httpContext)
    {
        var studentIdProp = targetType.GetProperty("StudentId", BindingFlags.Public | BindingFlags.Instance);
        if (studentIdProp is null || !studentIdProp.CanWrite || studentIdProp.PropertyType != typeof(StudentId))
        {
            return;
        }

        var contextStudentId = httpContext.RequestServices?.GetService<StudentContext>()?.CurrentStudentId;
        if (contextStudentId is not null)
        {
            studentIdProp.SetValue(entity, contextStudentId.Value);
            return;
        }

        var subClaim = httpContext.User.FindFirst("sub")?.Value;
        if (Guid.TryParse(subClaim, out var claimGuid))
        {
            studentIdProp.SetValue(entity, StudentId.From(claimGuid));
            return;
        }

        var current = (StudentId)(studentIdProp.GetValue(entity) ?? default(StudentId));
        if (current.Value == Guid.Empty)
        {
            studentIdProp.SetValue(entity, StudentId.New());
        }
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
