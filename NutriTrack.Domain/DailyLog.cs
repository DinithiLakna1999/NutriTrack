using System.Collections.ObjectModel;
using NutriTrack.Domain.Common;

namespace NutriTrack.Domain;

/// <summary>
/// Aggregate root for one user's day: the meal entries for a single (user, date) pair and their
/// derived totals.
/// </summary>
/// <remarks>
/// The aggregate guarantees that a single instance only ever holds entries of its own user and
/// date, each at most once. It does <b>not</b> enforce that only one DailyLog exists per
/// (user, date): uniqueness across instances is a persistence concern (PostgreSQL
/// <c>UNIQUE (user_id, log_date)</c>; Cosmos DB partition key <c>/userId</c> with an id derived
/// from the date). See docs/domain-model.md.
/// </remarks>
public sealed class DailyLog
{
    /// <summary>Decimal places of <see cref="Totals"/>; applied once, half away from zero.</summary>
    public const int TotalsDecimalPlaces = 2;

    private readonly List<MealEntry> _entries = [];
    private readonly ReadOnlyCollection<MealEntry> _readOnlyEntries;

    private DailyLog(UserId userId, LogDate date)
    {
        UserId = userId;
        Date = date;
        _readOnlyEntries = _entries.AsReadOnly();
    }

    public UserId UserId { get; }

    public LogDate Date { get; }

    /// <summary>The entries in the order they were added; a read-only view, cached so reads do not allocate.</summary>
    public IReadOnlyList<MealEntry> Entries => _readOnlyEntries;

    /// <summary>
    /// Sum of every entry's nutrition at full precision, rounded exactly once to
    /// <see cref="TotalsDecimalPlaces"/> with <see cref="MidpointRounding.AwayFromZero"/>.
    /// Computed on each read (O(n), no allocation); never cached and never rounded per entry.
    /// </summary>
    public MacroNutrients Totals
    {
        get
        {
            var sum = MacroNutrients.Zero;

            // List<T>'s struct enumerator: no allocation per read.
            foreach (var entry in _entries)
            {
                sum += entry.Nutrition;
            }

            return sum.Round(TotalsDecimalPlaces);
        }
    }

    /// <summary>Starts an empty log. Throws DAILYLOG_IDENTITY_REQUIRED when the user id or date is empty.</summary>
    public static DailyLog Create(UserId userId, LogDate date)
    {
        if (userId.IsEmpty || date.IsEmpty)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.DAILYLOG_IDENTITY_REQUIRED,
                "A daily log needs a user id and a date.");
        }

        return new DailyLog(userId, date);
    }

    /// <summary>
    /// Adds an entry. Everything is validated before the log changes, so a rejected add leaves it
    /// untouched. Checks, in order: null (<see cref="ArgumentNullException"/>); user
    /// (DAILYLOG_USER_MISMATCH); date (DAILYLOG_DATE_MISMATCH); an entry with the same id already
    /// present, including the same instance (DAILYLOG_DUPLICATE_ENTRY).
    /// </summary>
    public void AddEntry(MealEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.UserId != UserId)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.DAILYLOG_USER_MISMATCH,
                "The meal entry belongs to a different user than this daily log.");
        }

        if (entry.Date != Date)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.DAILYLOG_DATE_MISMATCH,
                $"The meal entry is for {entry.Date} but this daily log is for {Date}.");
        }

        if (IndexOf(entry.Id) >= 0)
        {
            throw new DomainRuleViolationException(
                DomainErrorCodes.DAILYLOG_DUPLICATE_ENTRY,
                $"Meal entry {entry.Id} is already in this daily log.");
        }

        _entries.Add(entry);
    }

    /// <summary>Removes the entry with <paramref name="id"/>. Returns false, changing nothing, when it is absent.</summary>
    public bool RemoveEntry(MealEntryId id)
    {
        var index = IndexOf(id);
        if (index < 0)
        {
            return false;
        }

        _entries.RemoveAt(index);
        return true;
    }

    private int IndexOf(MealEntryId id)
    {
        for (var i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
