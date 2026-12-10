namespace NutriTrack.Domain.Common;

/// <summary>
/// The id of the user who owns a record. The domain only carries it; it comes from the
/// authentication token (an opaque subject string, which may itself be a Guid), so it is
/// string-backed and compared ordinally. There is no <c>New()</c>: the domain never mints users.
/// </summary>
/// <remarks>
/// <c>default(UserId)</c> cannot be prevented for a struct, so it reports <see cref="IsEmpty"/>
/// and aggregates reject it with their own identity code.
/// </remarks>
public readonly record struct UserId
{
    private UserId(string value)
    {
        Value = value;
    }

    /// <summary>The trimmed id; empty only for <c>default(UserId)</c>.</summary>
    public string Value => field ?? string.Empty;

    /// <summary>True for <c>default(UserId)</c>, the only way to obtain an empty id.</summary>
    public bool IsEmpty => Value.Length == 0;

    /// <summary>Builds a user id, trimming the input. Throws <see cref="DomainErrorCodes.USER_ID_REQUIRED"/> when blank.</summary>
    public static UserId From(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainRuleViolationException(DomainErrorCodes.USER_ID_REQUIRED, "A user id must not be empty.");
        }

        return new UserId(value.Trim());
    }

    public bool Equals(UserId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;
}
