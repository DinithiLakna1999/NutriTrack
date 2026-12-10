using System.Reflection;
using System.Runtime.CompilerServices;
using NutriTrack.Domain;
using NutriTrack.Domain.Common;

namespace NutriTrack.Tests.Architecture;

/// <summary>
/// NFR3 and NFR4 by reflection: entities have no public setter (init included), are not records
/// (so <c>with</c> cannot skip validation), and no Domain type stores double or float.
/// </summary>
public class ImmutabilityTests
{
    private const BindingFlags AllInstanceAndStatic =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Type[] DomainTypes = typeof(Food).Assembly.GetExportedTypes();

    public static TheoryData<Type> Entities => new() { typeof(Food), typeof(MealEntry), typeof(DailyLog) };

    [Fact]
    public void DomainTypes_ScannedSet_ContainsMainDomainTypes()
    {
        Assert.Contains(typeof(Food), DomainTypes);
        Assert.Contains(typeof(MealEntry), DomainTypes);
        Assert.Contains(typeof(DailyLog), DomainTypes);
        Assert.Contains(typeof(MacroNutrients), DomainTypes);
    }

    [Theory]
    [MemberData(nameof(Entities))]
    public void Entities_PublicProperties_HaveNoSetterIncludingInit(Type type)
    {
        var settable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Where(p => p.GetSetMethod(nonPublic: false) is not null)
            .Select(p => IsInitOnly(p) ? $"{p.Name} (init)" : p.Name)
            .ToList();

        Assert.Empty(settable);
    }

    [Theory]
    [MemberData(nameof(Entities))]
    public void Entities_Declaration_IsNotARecord(Type type)
    {
        Assert.Null(type.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
    }

    [Fact]
    public void RecordDetector_SampleRecord_IsRecognised()
    {
        Assert.NotNull(typeof(SampleRecord).GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
    }

    [Fact]
    public void InitDetector_SampleInitAccessor_IsRecognised()
    {
        Assert.True(IsInitOnly(typeof(SampleRecord).GetProperty(nameof(SampleRecord.Value))!));
    }

    [Fact]
    public void DomainTypes_PublicFields_AreNotMutable()
    {
        var mutable = DomainTypes
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(f => !f.IsInitOnly && !f.IsLiteral)
            .Select(f => $"{f.DeclaringType?.Name}.{f.Name}")
            .ToList();

        Assert.Empty(mutable);
    }

    [Fact]
    public void DomainTypes_Members_UseNoDoubleFloatOrHalf()
    {
        var offending = DomainTypes
            .SelectMany(t => t.GetFields(AllInstanceAndStatic).Select(f => (Type: t, Name: f.Name, Member: f.FieldType))
                .Concat(t.GetProperties(AllInstanceAndStatic).Select(p => (Type: t, Name: p.Name, Member: p.PropertyType))))
            .Where(m => IsFloatingPoint(m.Member))
            .Select(m => $"{m.Type.Name}.{m.Name}")
            .ToList();

        Assert.Empty(offending);
    }

    [Fact]
    public void MealEntry_holds_no_reference_to_Food()
    {
        var members = typeof(MealEntry).GetFields(AllInstanceAndStatic).Select(f => (f.Name, Type: f.FieldType))
            .Concat(typeof(MealEntry).GetProperties(AllInstanceAndStatic).Select(p => (p.Name, Type: p.PropertyType)))
            .ToList();

        Assert.NotEmpty(members);
        Assert.DoesNotContain(members, m => m.Type == typeof(Food));
    }

    private static bool IsFloatingPoint(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying == typeof(double) || underlying == typeof(float) || underlying == typeof(Half);
    }

    private static bool IsInitOnly(PropertyInfo property) =>
        property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)) == true;

    private sealed record SampleRecord(int Value);
}
