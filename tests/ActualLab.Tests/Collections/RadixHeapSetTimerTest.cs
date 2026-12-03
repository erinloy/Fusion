namespace ActualLab.Tests.Collections;

public class RadixHeapSetTimerTest(ITestOutputHelper @out) : TestBase(@out)
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void TimerSetUsageKeepsEveryEntryFindable(int seed)
    {
        var rnd = new Random(seed);
        var heap = new RadixHeapSet<object>();
        var model = new Dictionary<object, long>();
        var values = Enumerable.Range(0, 64).Select(_ => new object()).ToArray();
        long clock = 0;
        for (var step = 0; step < 200_000; step++) {
            var value = values[rnd.Next(values.Length)];
            var priority = Math.Max(clock, clock + rnd.Next(-3, 200));
            switch (rnd.Next(6)) {
            case 0:
            case 1:
                if (heap.AddOrUpdateToHigher(priority, value) || !model.ContainsKey(value))
                    model[value] = model.TryGetValue(value, out var p0) ? Math.Max(p0, priority) : priority;
                break;
            case 2:
                if (heap.AddOrUpdateToLower(priority, value) || !model.ContainsKey(value))
                    model[value] = model.TryGetValue(value, out var p1) ? Math.Min(p1, priority) : priority;
                break;
            case 3:
                heap.AddOrUpdate(priority, value);
                model[value] = priority;
                break;
            case 4:
                heap.Remove(value, out _);
                model.Remove(value);
                break;
            default:
                foreach (var (v, p) in heap.ExtractMinSet(clock)) {
                    p.Should().Be(model[v]);
                    model.Remove(v);
                }
                clock++;
                break;
            }
            var held = heap.ToDictionary(e => e.Value, e => e.Priority);
            held.Should().BeEquivalentTo(model, $"step {step}");
            heap.Count.Should().Be(model.Count, $"step {step}");
            foreach (var v in model.Keys)
                heap.AddOrUpdateToHigher(clock, v).Should().BeFalse($"step {step}");
        }
    }
}

public class RadixHeapSetFaultTest(ITestOutputHelper @out) : TestBase(@out)
{
    private sealed class Faulty(int id)
    {
        public static int HashesLeft = int.MaxValue;
        public readonly int Id = id;

        // An insert that fails before it changes anything, as a Dictionary resize that runs out of memory does
        public override int GetHashCode()
            => HashesLeft != int.MaxValue && IsInsert() && Interlocked.Decrement(ref HashesLeft) < 0 ? throw new InsufficientMemoryException() : Id;

        private static bool IsInsert()
            => new System.Diagnostics.StackTrace().GetFrames().Any(f => f.GetMethod() is { } m
                && m.DeclaringType is { IsGenericType: true } t && t.GetGenericTypeDefinition() == typeof(Dictionary<,>)
                && m.Name is "Add" or "TryAdd" or "TryInsert");

        public override bool Equals(object? obj)
            => ReferenceEquals(this, obj);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AThrowMidUpdateLeavesEveryEntryFindable(int seed)
    {
        var rnd = new Random(seed);
        var values = Enumerable.Range(0, 48).Select(i => new Faulty(i)).ToArray();
        var throws = 0;
        for (var round = 0; round < 100; round++) {
            Faulty.HashesLeft = int.MaxValue;
            var heap = new RadixHeapSet<Faulty>(45);
            var model = new Dictionary<Faulty, long>();
            foreach (var v in values) {
                var p = rnd.Next(1, 4000);
                heap.AddOrUpdateToHigher(p, v);
                model[v] = p;
            }
            long clock = 0;
            for (var step = 0; step < 40; step++) {
                Faulty.HashesLeft = rnd.Next(0, 4);
                if (rnd.Next(3) == 0) {
                    var v = values[rnd.Next(values.Length)];
                    var p = clock + rnd.Next(0, 4000);
                    bool? changed = null;
                    try {
                        changed = heap.AddOrUpdateToHigher(p, v);
                    }
                    catch (InsufficientMemoryException) {
                        throws++;
                    }
                    Faulty.HashesLeft = int.MaxValue;
                    if (changed == true)
                        model[v] = p;
                }
                else {
                    for (var ticks = rnd.Next(1, 400); ticks > 0; ticks--) {
                        IReadOnlyDictionary<Faulty, long>? due = null;
                        try {
                            due = heap.ExtractMinSet(clock);
                        }
                        catch (InsufficientMemoryException) {
                            throws++;
                        }
                        Faulty.HashesLeft = int.MaxValue;
                        if (due is null)
                            break;
                        foreach (var (e, _) in due)
                            model.Remove(e);
                        clock++;
                        Faulty.HashesLeft = rnd.Next(0, 4);
                    }
                }
                Faulty.HashesLeft = int.MaxValue;
                heap.Count.Should().Be(model.Count, $"round {round} step {step}");
                heap.ToDictionary(e => e.Value, e => e.Priority).Should().BeEquivalentTo(model, $"round {round} step {step}");
            }
        }
        throws.Should().BeGreaterThan(0);
    }
}
