using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Huml.Net.Serialization;

/// <summary>
/// A thread-safe cache keyed by a (<see cref="Type"/>, <see cref="HumlNamingPolicy"/>) pair that
/// never keeps a collectible type <em>or</em> a collectible naming policy alive.
/// </summary>
/// <remarks>
/// <para>
/// The collectible-aware counterpart of <see cref="TypeKeyedCache{TValue}"/> for the caches whose
/// entries depend on the naming policy (property metadata, enum names). Entries go to one of three
/// stores, by which side of the key is collectible (GitHub issue #58):
/// </para>
/// <list type="bullet">
/// <item>Neither: a <see cref="ConcurrentDictionary{TKey,TValue}"/> keyed exactly as before, so
/// policy equality is still <see cref="HumlNamingPolicy.Equals(object)"/> and the hot path is
/// unchanged.</item>
/// <item>The type: a <see cref="ConditionalWeakTable{TKey,TValue}"/> keyed by the type, holding an
/// ordinary per-type dictionary of policies.</item>
/// <item>Only the policy: a <see cref="ConditionalWeakTable{TKey,TValue}"/> keyed by the policy
/// instance, holding an ordinary per-policy dictionary of (non-collectible) types.</item>
/// </list>
/// <para>
/// A weak table is only ever keyed on the collectible object itself. A table entry is a dependent
/// handle that keeps its value alive for as long as its key lives, independently of whether the
/// table is still reachable, so keying an entry on a long-lived object (a sentinel, a built-in
/// policy singleton) whose value refers back to a collectible type would root that type forever.
/// </para>
/// </remarks>
/// <typeparam name="TValue">The cached value type.</typeparam>
internal sealed class TypePolicyKeyedCache<TValue>
{
    // Stands in for a null policy inside the per-type dictionaries (ConcurrentDictionary keys must
    // be non-null). Only ever stored in ordinary dictionaries, never as a weak-table key.
    private static readonly object NoPolicy = new();

    private readonly ConcurrentDictionary<(Type, HumlNamingPolicy?), TValue> _strong = new();
    private readonly ConditionalWeakTable<Type, ConcurrentDictionary<object, TValue>> _byCollectibleType = new();
    private readonly ConditionalWeakTable<HumlNamingPolicy, ConcurrentDictionary<Type, TValue>> _byCollectiblePolicy = new();

    /// <summary>
    /// Returns the cached value for (<paramref name="type"/>, <paramref name="policy"/>), computing
    /// it with <paramref name="factory"/> on first use. The factory may run more than once under a
    /// race; the first stored value wins.
    /// </summary>
    internal TValue GetOrAdd(Type type, HumlNamingPolicy? policy, Func<Type, HumlNamingPolicy?, TValue> factory)
    {
        if (CollectibleTypes.IsCollectible(type))
        {
            var byPolicy = _byCollectibleType.GetValue(type, static _ => new ConcurrentDictionary<object, TValue>());
            var policyKey = (object?)policy ?? NoPolicy;
            return byPolicy.TryGetValue(policyKey, out var cached)
                ? cached
                : byPolicy.GetOrAdd(policyKey, factory(type, policy));
        }

        if (policy is not null && CollectibleTypes.IsCollectible(policy.GetType()))
        {
            var byType = _byCollectiblePolicy.GetValue(policy, static _ => new ConcurrentDictionary<Type, TValue>());
            return byType.TryGetValue(type, out var cached)
                ? cached
                : byType.GetOrAdd(type, factory(type, policy));
        }

        return _strong.GetOrAdd((type, policy), static (key, f) => f(key.Item1, key.Item2), factory);
    }

    /// <summary>Removes every entry. Intended for test isolation.</summary>
    internal void Clear()
    {
        _strong.Clear();
        _byCollectibleType.Clear();
        _byCollectiblePolicy.Clear();
    }
}
