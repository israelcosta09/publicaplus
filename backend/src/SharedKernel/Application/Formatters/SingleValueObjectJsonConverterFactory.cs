using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.SharedKernel.Application.Formatters;

public sealed class SingleValueObjectJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        if (!typeToConvert.IsDefined(typeof(ValueObjectAttribute), false))
        {
            return false;
        }

        return typeToConvert.GetProperties(BindingFlags.Public | BindingFlags.Instance).Length == 1;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var property = typeToConvert.GetProperties(BindingFlags.Public | BindingFlags.Instance)[0];
        var converterType = typeof(SingleValueObjectJsonConverter<,>).MakeGenericType(typeToConvert, property.PropertyType);
        return (JsonConverter)Activator.CreateInstance(converterType, property)!;
    }
}

public sealed class SingleValueObjectJsonConverter<TValueObject, TProperty>(PropertyInfo property) : JsonConverter<TValueObject>
{
    public override TValueObject? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var rawValue = JsonSerializer.Deserialize<TProperty>(ref reader, options);
        if (rawValue is null)
        {
            return default;
        }

        var fromMethod = typeof(TValueObject).GetMethod(
            "From",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(TProperty)]);

        if (fromMethod is not null)
        {
            try
            {
                return (TValueObject?)fromMethod.Invoke(null, [rawValue]);
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                throw ex.InnerException;
            }
        }

        return (TValueObject?)Activator.CreateInstance(typeof(TValueObject), rawValue);
    }

    public override void Write(Utf8JsonWriter writer, TValueObject value, JsonSerializerOptions options)
    {
        var propertyValue = property.GetValue(value);
        JsonSerializer.Serialize(writer, propertyValue, typeof(TProperty), options);
    }
}
