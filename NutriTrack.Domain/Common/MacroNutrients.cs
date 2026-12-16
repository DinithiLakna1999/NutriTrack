namespace NutriTrack.Domain.Common;

/// <summary>
/// Calories and macronutrients (grams), all <see cref="decimal"/> so sums are exact and
/// deterministic. A readonly record struct: value equality and no heap allocation when summed.
/// </summary>
/// <remarks>
/// It validates nothing itself; <see cref="Food"/> owns the nutrition rules. Rounding is never
/// applied implicitly: only <see cref="Round"/> rounds, and <see cref="DailyLog.Totals"/> calls it
/// exactly once on the sum.
/// </remarks>
public readonly record struct MacroNutrients(decimal Calories, decimal Protein, decimal Carbs, decimal Fat)
{
    /// <summary>All four values zero; the start of every sum.</summary>
    public static MacroNutrients Zero => default;

    public static MacroNutrients operator +(MacroNutrients left, MacroNutrients right) =>
        new(
            left.Calories + right.Calories,
            left.Protein + right.Protein,
            left.Carbs + right.Carbs,
            left.Fat + right.Fat);

    /// <summary>Multiplies every value by <paramref name="factor"/> at full decimal precision, without rounding.</summary>
    public MacroNutrients Scale(decimal factor) =>
        new(Calories * factor, Protein * factor, Carbs * factor, Fat * factor);

    /// <summary>Rounds every value to <paramref name="decimals"/> places, half away from zero (0.005 becomes 0.01).</summary>
    public MacroNutrients Round(int decimals) =>
        new(
            Math.Round(Calories, decimals, MidpointRounding.AwayFromZero),
            Math.Round(Protein, decimals, MidpointRounding.AwayFromZero),
            Math.Round(Carbs, decimals, MidpointRounding.AwayFromZero),
            Math.Round(Fat, decimals, MidpointRounding.AwayFromZero));
}
