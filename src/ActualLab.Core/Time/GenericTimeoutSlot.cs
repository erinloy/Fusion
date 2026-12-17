namespace ActualLab.Time;

/// <summary>
/// Pairs an <see cref="IGenericTimeoutHandler"/> with an argument for use in timer sets.
/// </summary>
public readonly record struct GenericTimeoutSlot(IGenericTimeoutHandler Handler, object? Argument)
{
    // Equality relies solely on referential equality of a Handler
    public bool Equals(GenericTimeoutSlot other) => ReferenceEquals(Handler, other.Handler);
    // an IIdentityHashed handler (a Computed) hashes by its own identity number: no runtime identity hash, so no sync block beside its lock
    public override int GetHashCode() => Handler is IIdentityHashed ? Handler.GetHashCode() : RuntimeHelpers.GetHashCode(Handler);
}
