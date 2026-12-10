namespace NutriTrack.Domain.Common;

/// <summary>
/// Strongly-typed, Guid-backed id of a <see cref="MealEntry"/>, so ids of different entities cannot be swapped.
/// </summary>
/// <remarks>
/// <c>default(MealEntryId)</c> wraps <see cref="Guid.Empty"/> and reports <see cref="IsEmpty"/>;
/// <see cref="From"/> refuses to build that value.
/// </remarks>
public readonly record struct MealEntryId
{
    private MealEntryId(Guid value)
    {
        Value = value;
    }

    public Guid Value { get; }

    /// <summary>True for <c>default(MealEntryId)</c>.</summary>
    public bool IsEmpty => Value == Guid.Empty;

    /// <summary>Mints a new, non-empty id.</summary>
    public static MealEntryId New() => new(Guid.NewGuid());

    /// <summary>Wraps an existing id. Throws <see cref="DomainErrorCodes.ENTITY_ID_REQUIRED"/> for <see cref="Guid.Empty"/>.</summary>
    public static MealEntryId From(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new DomainRuleViolationException(DomainErrorCodes.ENTITY_ID_REQUIRED, "An entity id must not be empty.");
        }

        return new MealEntryId(value);
    }

    public override string ToString() => Value.ToString();
}
