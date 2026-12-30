using PublicaPlus.SharedKernel.Domain.Attributes;

namespace PublicaPlus.DegreePlanning.Service.Domain.Planning;

[ValueObject]
public readonly record struct AdjustmentHistoryId(Guid Value)
{
    public static AdjustmentHistoryId New() => new(Guid.NewGuid());

    public static AdjustmentHistoryId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
