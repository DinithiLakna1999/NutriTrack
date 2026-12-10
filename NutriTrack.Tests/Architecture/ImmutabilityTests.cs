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
    public void Scanned_set_contains_the_main_domain_types()
    {
        Assert.Contains(typeof(Food), DomainTypes);
        Assert.Contains(typeof(MealEntry), DomainTypes);
        Assert.Contains(typeof(DailyLog), DomainTypes);
        Assert.Contains(typeof(MacroNutrients), DomainTypes);
    }

    [Theory]
    [MemberData(nameof(Entities))]
    public void Entities_have_no_public_setter_including_init(Type type)
    {
        var settable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Where(p => p.GetSetMethod(nonPublic: false) is not null)
            .Select(p => IsInitOnly(p) ? $"{p.Name} (init)" : p.Name)
            .ToList();

        Assert.Empty(settable);
    }

    [Theory]
    [MemberData(nameof(Entities))]
    public void Entities_are_not_records(Type type)
    {
        Assert.Null(type.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
    }

    [Fact]
    public void Record_detector_recognises_a_record()
    {
        Assert.NotNull(typeof(SampleRecord).GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance));
    }

    [Fact]
    public void Init_detector_recognises_an_init_accessor()
    {
        Assert.True(IsInitOnly(typeof(SampleRecord).GetProperty(nameof(SampleRecord.Value))!));
    }

    [Fact]
    public void Domain_types_expose_no_mutable_public_field()
    {
        var mutable = DomainTypes
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(f => !f.IsInitOnly && !f.IsLiteral)
            .Select(f => $"{f.DeclaringType?.Name}.{f.Name}")
            .ToList();

        Assert.Empty(mutable);
    }

    [Fact]
    public void No_domain_type_stores_or_exposes_double_or_float()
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
