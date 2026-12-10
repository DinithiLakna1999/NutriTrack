using System.Diagnostics;
using NutriTrack.Domain;
using NutriTrack.Domain.Common;
using static NutriTrack.Tests.Domain.TestData;

namespace NutriTrack.Tests.Domain;

/// <summary>NFR2: Totals is O(n), allocation-free per read, and fast for 1,000 entries.</summary>
/// <remarks>
/// Runs in the non-parallel <see cref="TimingCollection"/> so the wall-clock and allocation
/// measurements are not disturbed by the parallel collections enabled in xunit.runner.json.
/// </remarks>
[Collection(TimingCollection.Name)]
public class DailyLogPerformanceTests
{
    private const int EntryCount = 1_000;

    [Fact]
    public void Reading_totals_and_entries_repeatedly_allocates_nothing()
    {
        var log = LogWithEntries();
        _ = log.Totals; // warm up (JIT)
        _ = log.Entries;

        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = MacroNutrients.Zero;
        for (var i = 0; i < 100; i++)
        {
            sum += log.Totals;
            _ = log.Entries;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(100 * log.Totals.Calories, sum.Calories);
    }

    [Fact]
    public void Aggregating_1000_entries_takes_under_one_millisecond()
    {
        var log = LogWithEntries();
        _ = log.Totals; // warm up (JIT)

        var best = TimeSpan.MaxValue;
        for (var run = 0; run < 5; run++)
        {
            var stopwatch = Stopwatch.StartNew();
            _ = log.Totals;
            stopwatch.Stop();
            if (stopwatch.Elapsed < best)
            {
                best = stopwatch.Elapsed;
            }
        }

        Assert.True(best < TimeSpan.FromMilliseconds(1), $"Best of 5 was {best.TotalMilliseconds} ms.");
        Assert.Equal(EntryCount * 1.25m, log.Totals.Calories);
    }

    private static DailyLog LogWithEntries()
    {
        var log = DailyLog.Create(UserA, March1);
        for (var i = 0; i < EntryCount; i++)
        {
            log.AddEntry(EntryWith(new MacroNutrients(1.25m, 0.1m, 0.2m, 0.3m)));
        }

        return log;
    }
}
