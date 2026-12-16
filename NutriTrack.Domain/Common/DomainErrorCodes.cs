namespace NutriTrack.Domain.Common;

/// <summary>
/// The catalogue of domain rule codes carried by <see cref="DomainRuleViolationException.Code"/>.
/// Each value equals its constant name and names exactly one rule. The table in
/// docs/domain-model.md must list every constant here.
/// </summary>
public static class DomainErrorCodes
{
    /// <summary>Food name is null, empty or whitespace.</summary>
    public const string FOOD_NAME_REQUIRED = "FOOD_NAME_REQUIRED";

    /// <summary>Serving unit is null, empty or whitespace (Food or <see cref="ServingUnit.From"/>).</summary>
    public const string FOOD_SERVING_UNIT_REQUIRED = "FOOD_SERVING_UNIT_REQUIRED";

    /// <summary>Food serving size is zero or negative.</summary>
    public const string FOOD_SERVING_SIZE_INVALID = "FOOD_SERVING_SIZE_INVALID";

    /// <summary>Food calories are &lt;= 0 or above <see cref="Food.MaxCaloriesPerServing"/>, or a macro is negative.</summary>
    public const string FOOD_NUTRITION_INVALID = "FOOD_NUTRITION_INVALID";

    /// <summary>Meal entry quantity is zero or negative.</summary>
    public const string MEAL_QUANTITY_NON_POSITIVE = "MEAL_QUANTITY_NON_POSITIVE";

    /// <summary>Meal entry user id is empty or its log date is default.</summary>
    public const string MEAL_IDENTITY_REQUIRED = "MEAL_IDENTITY_REQUIRED";

    /// <summary>Meal entry creation timestamp is not <see cref="DateTimeKind.Utc"/>.</summary>
    public const string MEAL_CREATED_AT_INVALID = "MEAL_CREATED_AT_INVALID";

    /// <summary>Daily log user id is empty or its date is default.</summary>
    public const string DAILYLOG_IDENTITY_REQUIRED = "DAILYLOG_IDENTITY_REQUIRED";

    /// <summary>An entry added to a daily log belongs to a different user.</summary>
    public const string DAILYLOG_USER_MISMATCH = "DAILYLOG_USER_MISMATCH";

    /// <summary>An entry added to a daily log is for a different date.</summary>
    public const string DAILYLOG_DATE_MISMATCH = "DAILYLOG_DATE_MISMATCH";

    /// <summary>An entry with the same <see cref="MealEntryId"/> is already in the daily log.</summary>
    public const string DAILYLOG_DUPLICATE_ENTRY = "DAILYLOG_DUPLICATE_ENTRY";

    /// <summary><see cref="UserId.From"/> was given a null, empty or whitespace value.</summary>
    public const string USER_ID_REQUIRED = "USER_ID_REQUIRED";

    /// <summary><see cref="FoodId.From"/> or <see cref="MealEntryId.From"/> was given <see cref="Guid.Empty"/>.</summary>
    public const string ENTITY_ID_REQUIRED = "ENTITY_ID_REQUIRED";

    /// <summary><see cref="LogDate.From"/> was given the default <see cref="DateOnly"/>.</summary>
    public const string LOG_DATE_REQUIRED = "LOG_DATE_REQUIRED";
}
