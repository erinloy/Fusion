namespace ActualLab.Collections.Slim;

/// <summary>
/// An <see cref="IEqualityComparer{T}"/> that compares reference type instances
/// by reference identity rather than value equality.
/// </summary>
public sealed class ReferenceEqualityComparer<T> : IEqualityComparer<T>
    where T : class
{
    public static readonly ReferenceEqualityComparer<T> Instance = new();

    public bool Equals(T? x, T? y) => ReferenceEquals(x, y);
    // An IIdentityHashed type's own hash stands for its identity: the runtime's identity hash is never taken for it (see IIdentityHashed)
    private static readonly bool AllIdentityHashed = typeof(IIdentityHashed).IsAssignableFrom(typeof(T));

    public int GetHashCode(T obj)
        => AllIdentityHashed || obj is IIdentityHashed ? obj.GetHashCode() : RuntimeHelpers.GetHashCode(obj);
}
