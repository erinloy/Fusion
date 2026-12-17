namespace ActualLab;

/// <summary>
/// Marks a type whose <see cref="object.GetHashCode"/> already stands for its identity: a number fixed at construction and
/// (practically) unique to the instance. A reference-identity set or timer slot asks it instead of
/// <see cref="RuntimeHelpers.GetHashCode(object)"/>.
/// </summary>
/// <remarks>
/// Why: the runtime keeps an identity hash in the object header, and so does a thin lock. An object that holds both inflates a
/// native sync block (~100 B, process heap) that the runtime reuses but never returns to the OS. A <c>Computed</c> locks itself and
/// sat in reference sets and keep-alive timer slots, so every live computed carried one: a mesh broker held 10.4M at its peak,
/// ~1.2 GB of native memory for the rest of its life (ziltch 2026-12-17).
/// </remarks>
public interface IIdentityHashed { }
