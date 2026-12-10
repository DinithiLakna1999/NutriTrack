namespace NutriTrack.Tests.Domain;

/// <summary>
/// Tests that measure time or allocations. xUnit runs this collection on its own, never in
/// parallel with another collection, so the measurements stay stable.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimingCollection
{
    public const string Name = "Timing";
}
