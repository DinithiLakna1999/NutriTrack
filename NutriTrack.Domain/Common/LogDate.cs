using System.Globalization;

namespace NutriTrack.Domain.Common;

/// <summary>
/// The calendar date a meal is logged against. It is the user's <em>local</em> calendar date,
/// not a UTC instant: resolving the user's time zone belongs to the API layer, and the domain
/// only receives the resulting date.
/// </summary>
/// <remarks>
/// A wrapper rather than a raw <see cref="DateOnly"/> so the non-default invariant cannot be
/// bypassed at the aggregate boundary. <c>default(LogDate)</c> reports <see cref="IsEmpty"/>.
/// </remarks>
public readonly record struct LogDate
{
    private LogDate(DateOnly value)
    {
        Value = value;
    }

    public DateOnly Value { get; }

    /// <summary>True for <c>default(LogDate)</c> (0001-01-01).</summary>
    public bool IsEmpty => Value == default;

    /// <summary>Wraps a date. Throws <see cref="DomainErrorCodes.LOG_DATE_REQUIRED"/> for the default date.</summary>
    public static LogDate From(DateOnly value)
    {
        if (value == default)
        {
            throw new DomainRuleViolationException(DomainErrorCodes.LOG_DATE_REQUIRED, "A log date must not be the default date.");
        }

        return new LogDate(value);
    }

    /// <summary>ISO 8601 calendar date, <c>yyyy-MM-dd</c>.</summary>
    public override string ToString() => Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
