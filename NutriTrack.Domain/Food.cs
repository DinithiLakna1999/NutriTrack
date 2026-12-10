using NutriTrack.Domain.Common;

namespace NutriTrack.Domain;

/// <summary>
/// A catalogue food with its nutrition per serving. Immutable: a correction is expressed with
/// <see cref="WithCorrectedDetails"/>, which returns a new validated instance with the same id.
/// </summary>
/// <remarks>
/// A sealed class, not a record, so <c>with</c> cannot produce an instance that skipped
/// <see cref="Validate"/>. Rehydration by a future persistence layer is a documented follow-up
/// (docs/domain-model.md); there is deliberately no constructor for it yet.
/// </remarks>
public sealed class Food
{
    /// <summary>
    /// Upper bound for calories per serving; anything above is treated as a data-entry error
    /// (for example a misplaced digit). Exactly 9,000 kcal is valid. See docs/domain-model.md.
    /// </summary>
    public const decimal MaxCaloriesPerServing = 9000m;

    private Food(FoodId id, string name, ServingUnit servingUnit, decimal servingSize, MacroNutrients nutritionPerServing)
    {
        Id = id;
        Name = name;
        ServingUnit = servingUnit;
        ServingSize = servingSize;
        NutritionPerServing = nutritionPerServing;
    }

    public FoodId Id { get; }

    /// <summary>Trimmed, non-empty display name.</summary>
    public string Name { get; }

    public ServingUnit ServingUnit { get; }

    /// <summary>Size of one serving in <see cref="ServingUnit"/>; always greater than zero.</summary>
    public decimal ServingSize { get; }

    /// <summary>Nutrition for one serving of <see cref="ServingSize"/>.</summary>
    public MacroNutrients NutritionPerServing { get; }

    /// <summary>Creates a food with a new <see cref="FoodId"/> after validating every value.</summary>
    /// <exception cref="DomainRuleViolationException">A rule is violated; see <see cref="Validate"/> for the order.</exception>
    public static Food Create(string? name, string? servingUnit, decimal servingSize, MacroNutrients nutritionPerServing)
    {
        var (validName, validUnit) = Validate(name, servingUnit, servingSize, nutritionPerServing);
        return new Food(FoodId.New(), validName, validUnit, servingSize, nutritionPerServing);
    }

    /// <summary>
    /// Returns a corrected copy with the same <see cref="Id"/>, validated by the same rules as
    /// <see cref="Create"/>. This instance is left unchanged.
    /// </summary>
    public Food WithCorrectedDetails(string? name, string? servingUnit, decimal servingSize, MacroNutrients nutritionPerServing)
    {
        var (validName, validUnit) = Validate(name, servingUnit, servingSize, nutritionPerServing);
        return new Food(Id, validName, validUnit, servingSize, nutritionPerServing);
    }

    /// <summary>
    /// The single home of the Food rules, checked in this order (the first failure wins):
    /// 1. name blank: FOOD_NAME_REQUIRED;
    /// 2. unit blank: FOOD_SERVING_UNIT_REQUIRED (via <see cref="ServingUnit.From"/>);
    /// 3. serving size &lt;= 0: FOOD_SERVING_SIZE_INVALID;
    /// 4. calories &lt;= 0 or &gt; <see cref="MaxCaloriesPerServing"/>, or any macro &lt; 0: FOOD_NUTRITION_INVALID.
    /// </summary>
    private static (string Name, ServingUnit Unit) Validate(
        string? name,
        string? servingUnit,
        decimal servingSize,
        MacroNutrients nutrition)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainRuleViolationException(DomainErrorCodes.FOOD_NAME_REQUIRED, "A food name must not be empty.");
        }

        var unit = ServingUnit.From(servingUnit);

        if (servingSize <= 0m)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.FOOD_SERVING_SIZE_INVALID,
                $"Serving size must be greater than zero but was {servingSize}.");
        }

        if (nutrition.Calories <= 0m
            || nutrition.Calories > MaxCaloriesPerServing
            || nutrition.Protein < 0m
            || nutrition.Carbs < 0m
            || nutrition.Fat < 0m)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.FOOD_NUTRITION_INVALID,
                $"Calories must be greater than 0 and at most {MaxCaloriesPerServing}, and protein, carbs and fat must not be negative.");
        }

        return (name.Trim(), unit);
    }
}
