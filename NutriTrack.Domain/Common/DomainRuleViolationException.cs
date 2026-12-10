namespace NutriTrack.Domain.Common;

/// <summary>
/// Thrown when a domain invariant is violated. Every rule is identified by a stable,
/// machine-readable <see cref="Code"/> (see <see cref="DomainErrorCodes"/>) so tests and the
/// future API layer can depend on the code instead of the message text.
/// </summary>
/// <remarks>
/// One exception type with a code, rather than one subclass per rule, is a deliberate choice:
/// see docs/adr (domain-rule-violations-use-one-exception-with-stable-string-codes).
/// </remarks>
public sealed class DomainRuleViolationException : Exception
{
    public DomainRuleViolationException(string code, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
    }

    /// <summary>The stable rule code, one of the <see cref="DomainErrorCodes"/> constants.</summary>
    public string Code { get; }
}
