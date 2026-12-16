namespace NutriTrack.Domain.Common;

/// <summary>
/// The unit a serving and a meal quantity are expressed in, for example "g", "ml" or "portion".
/// The text is trimmed but its case is kept as entered.
/// </summary>
/// <remarks>
/// A serving unit only exists through a <see cref="Food"/>, so a blank unit is reported with the
/// Food rule's code, <see cref="DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED"/>, on every path.
/// <c>default(ServingUnit)</c> reports <see cref="IsEmpty"/>.
/// </remarks>
public readonly record struct ServingUnit
{
    private ServingUnit(string value)
    {
        Value = value;
    }

    /// <summary>The trimmed unit; empty only for <c>default(ServingUnit)</c>.</summary>
    public string Value => field ?? string.Empty;

    public bool IsEmpty => Value.Length == 0;

    /// <summary>Builds a unit, trimming the input. Throws <see cref="DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED"/> when blank.</summary>
    public static ServingUnit From(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainRuleViolationException(DomainErrorCodes.FOOD_SERVING_UNIT_REQUIRED, "A serving unit must not be empty.");
        }

        return new ServingUnit(value.Trim());
    }

    public bool Equals(ServingUnit other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;
}
