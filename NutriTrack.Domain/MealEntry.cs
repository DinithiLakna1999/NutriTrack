using NutriTrack.Domain.Common;

namespace NutriTrack.Domain;

/// <summary>
/// One logged meal: a quantity of a food eaten by a user on a date, with the nutrition captured
/// at the moment it was logged.
/// </summary>
/// <remarks>
/// The entry deliberately holds <b>no reference to <see cref="Food"/></b>, only its
/// <see cref="FoodId"/> for traceability plus a copy of the name, unit and scaled nutrition.
/// That absence is what makes the snapshot a snapshot: correcting the food later cannot change
/// this entry or any daily total computed from it. No value is rounded here.
/// </remarks>
public sealed class MealEntry
{
    private MealEntry(
        MealEntryId id,
        UserId userId,
        FoodId foodId,
        LogDate date,
        DateTime createdAtUtc,
        string displayName,
        ServingUnit servingUnit,
        decimal quantity,
        MacroNutrients nutrition)
    {
        Id = id;
        UserId = userId;
        FoodId = foodId;
        Date = date;
        CreatedAtUtc = createdAtUtc;
        DisplayName = displayName;
        ServingUnit = servingUnit;
        Quantity = quantity;
        Nutrition = nutrition;
    }

    public MealEntryId Id { get; }

    public UserId UserId { get; }

    /// <summary>The source food, kept for traceability only.</summary>
    public FoodId FoodId { get; }

    /// <summary>The user's local calendar date the meal is logged against.</summary>
    public LogDate Date { get; }

    /// <summary>When the entry was created, supplied by the caller; always <see cref="DateTimeKind.Utc"/>.</summary>
    public DateTime CreatedAtUtc { get; }

    /// <summary>Snapshot of the food name.</summary>
    public string DisplayName { get; }

    /// <summary>Snapshot of the food serving unit; <see cref="Quantity"/> is expressed in it.</summary>
    public ServingUnit ServingUnit { get; }

    /// <summary>Amount eaten, in <see cref="ServingUnit"/>; always greater than zero.</summary>
    public decimal Quantity { get; }

    /// <summary>Nutrition for <see cref="Quantity"/>, at full decimal precision (not rounded).</summary>
    public MacroNutrients Nutrition { get; }

    /// <summary>
    /// Creates an entry for <paramref name="quantity"/> of <paramref name="food"/>, expressed in the
    /// food's serving unit. Nutrition is <c>food.NutritionPerServing.Scale(quantity / food.ServingSize)</c>.
    /// Checks, in order: food is not null (<see cref="ArgumentNullException"/>, a programming error);
    /// identity (MEAL_IDENTITY_REQUIRED); quantity (MEAL_QUANTITY_NON_POSITIVE);
    /// <paramref name="createdAtUtc"/> kind is UTC (MEAL_CREATED_AT_INVALID).
    /// </summary>
    public static MealEntry Create(Food food, decimal quantity, UserId userId, LogDate date, DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(food);

        if (userId.IsEmpty || date.IsEmpty)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.MEAL_IDENTITY_REQUIRED,
                "A meal entry needs a user id and a log date.");
        }

        if (quantity <= 0m)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.MEAL_QUANTITY_NON_POSITIVE,
                $"Quantity must be greater than zero but was {quantity}.");
        }

        // Also rejects default(DateTime), whose Kind is Unspecified.
        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.MEAL_CREATED_AT_INVALID,
                $"CreatedAtUtc must have DateTimeKind.Utc but was {createdAtUtc.Kind}.");
        }

        var nutrition = food.NutritionPerServing.Scale(quantity / food.ServingSize);

        return new MealEntry(
            MealEntryId.New(),
            userId,
            food.Id,
            date,
            createdAtUtc,
            food.Name,
            food.ServingUnit,
            quantity,
            nutrition);
    }
}
