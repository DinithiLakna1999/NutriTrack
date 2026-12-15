using NutriTrack.Domain.Common;

namespace NutriTrack.Tests.Domain;

/// <summary>
/// The exception contract that every rule test depends on (ADR-P4): one sealed type whose
/// <see cref="DomainRuleViolationException.Code"/> is required and kept unchanged. The code
/// catalogue itself (unique, documented, each thrown by its rule) is guarded by
/// <c>Architecture/DomainErrorCodesTests</c>.
/// </summary>
public class DomainRuleViolationExceptionTests
{
    [Fact]
    public void Constructor_ValidCode_ExposesCodeUnchanged()
    {
        var ex = new DomainRuleViolationException(DomainErrorCodes.FOOD_NAME_REQUIRED, "A food needs a name.");

        Assert.Equal(DomainErrorCodes.FOOD_NAME_REQUIRED, ex.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_NullOrWhitespaceCode_ThrowsArgumentException(string? code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new DomainRuleViolationException(code!, "A rule was violated."));
    }

    [Fact]
    public void Type_Declaration_IsSealed()
    {
        Assert.True(typeof(DomainRuleViolationException).IsSealed, "Callers catch exactly one type and switch on Code (ADR-P4).");
    }
}
