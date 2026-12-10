using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

public class DailyLogTests
{
    [Fact]
    public void Create_keeps_identity_and_starts_empty()
    {
        var log = DailyLog.Create(UserA, March1);

        Assert.Equal(UserA, log.UserId);
        Assert.Equal(March1, log.Date);
        Assert.Empty(log.Entries);
    }

    [Fact]
    public void Create_rejects_empty_user_id()
    {
        AssertRuleViolation(DomainErrorCodes.DAILYLOG_IDENTITY_REQUIRED, () => DailyLog.Create(default, March1));
    }

    [Fact]
    public void Create_rejects_default_date()
    {
        AssertRuleViolation(DomainErrorCodes.DAILYLOG_IDENTITY_REQUIRED, () => DailyLog.Create(UserA, default));
    }

    [Fact]
    public void AddEntry_accepts_a_matching_entry_exactly_once()
    {
        var log = DailyLog.Create(UserA, March1);
        var entry = MealEntry.Create(GreekYoghurt(), 150m, UserA, March1, CreatedAt);

        log.AddEntry(entry);

        Assert.Same(entry, Assert.Single(log.Entries));
    }

    [Fact]
    public void AddEntry_rejects_an_entry_for_another_date_and_leaves_the_log_unchanged()
    {
        var (log, existing) = LogWithOneEntry();
        var before = log.Totals;

        AssertRuleViolation(
            DomainErrorCodes.DAILYLOG_DATE_MISMATCH,
            () => log.AddEntry(MealEntry.Create(GreekYoghurt(), 100m, UserA, March2, CreatedAt)));

        AssertUnchanged(log, existing, before);
    }

    [Fact]
    public void AddEntry_rejects_an_entry_for_another_user_and_leaves_the_log_unchanged()
    {
        var (log, existing) = LogWithOneEntry();
        var before = log.Totals;

        AssertRuleViolation(
            DomainErrorCodes.DAILYLOG_USER_MISMATCH,
            () => log.AddEntry(MealEntry.Create(GreekYoghurt(), 100m, UserB, March1, CreatedAt)));

        AssertUnchanged(log, existing, before);
    }

    [Fact]
    public void AddEntry_checks_user_before_date()
    {
        var log = DailyLog.Create(UserA, March1);

        AssertRuleViolation(
            DomainErrorCodes.DAILYLOG_USER_MISMATCH,
            () => log.AddEntry(MealEntry.Create(GreekYoghurt(), 100m, UserB, March2, CreatedAt)));
    }

    [Fact]
    public void AddEntry_rejects_the_same_instance_twice_and_leaves_the_log_unchanged()
    {
        var (log, existing) = LogWithOneEntry();
        var before = log.Totals;

        AssertRuleViolation(DomainErrorCodes.DAILYLOG_DUPLICATE_ENTRY, () => log.AddEntry(existing));

        AssertUnchanged(log, existing, before);
    }

    [Fact]
    public void AddEntry_rejects_null()
    {
        var log = DailyLog.Create(UserA, March1);

        Assert.Throws<ArgumentNullException>(() => log.AddEntry(null!));
    }

    [Fact]
    public void RemoveEntry_removes_once_then_reports_absent()
    {
        var (log, existing) = LogWithOneEntry();
        var other = EntryWithCalories(10m);
        log.AddEntry(other);

        Assert.True(log.RemoveEntry(existing.Id));
        Assert.False(log.RemoveEntry(existing.Id));

        Assert.Same(other, Assert.Single(log.Entries));
    }

    [Fact]
    public void RemoveEntry_with_an_unknown_id_returns_false_and_changes_nothing()
    {
        var (log, existing) = LogWithOneEntry();
        var before = log.Totals;

        Assert.False(log.RemoveEntry(MealEntryId.New()));

        AssertUnchanged(log, existing, before);
    }

    [Fact]
    public void A_removed_entry_can_be_added_again()
    {
        var (log, existing) = LogWithOneEntry();

        log.RemoveEntry(existing.Id);
        log.AddEntry(existing);

        Assert.Same(existing, Assert.Single(log.Entries));
    }

    [Fact]
    public void Entries_is_read_only_to_callers_and_the_same_view_on_every_read()
    {
        var (log, _) = LogWithOneEntry();

        Assert.IsNotType<List<MealEntry>>(log.Entries);
        Assert.True(((ICollection<MealEntry>)log.Entries).IsReadOnly);
        Assert.Throws<NotSupportedException>(() => ((ICollection<MealEntry>)log.Entries).Clear());
        Assert.Same(log.Entries, log.Entries);
    }

    [Fact]
    public void Entries_view_reflects_later_additions()
    {
        var log = DailyLog.Create(UserA, March1);
        var view = log.Entries;

        log.AddEntry(EntryWithCalories(1m));

        Assert.Single(view);
    }

    private static (DailyLog Log, MealEntry Existing) LogWithOneEntry()
    {
        var log = DailyLog.Create(UserA, March1);
        var existing = MealEntry.Create(GreekYoghurt(), 150m, UserA, March1, CreatedAt);
        log.AddEntry(existing);
        return (log, existing);
    }

    private static void AssertUnchanged(DailyLog log, MealEntry existing, MacroNutrients totalsBefore)
    {
        Assert.Same(existing, Assert.Single(log.Entries));
        Assert.Equal(totalsBefore, log.Totals);
    }
}
