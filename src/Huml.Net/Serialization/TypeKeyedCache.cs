using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Huml.Net.Serialization;

/// <summary>
/// A thread-safe cache keyed by <see cref="Type"/> that never keeps a collectible type alive.
/// </summary>
/// <remarks>
/// <para>
/// Types from ordinary (non-collectible) assemblies live for the life of the process, so they are
/// cached in a <see cref="ConcurrentDictionary{TKey,TValue}"/> exactly as before — the hot path is
/// unchanged. Types from a collectible <c>AssemblyLoadContext</c> (plug-ins that a host unloads
/// and reloads) are cached in a <see cref="ConditionalWeakTable{TKey,TValue}"/> instead, which
/// holds its key weakly: once the plug-in's context is unloaded and its types are unreachable, the
/// entry disappears and the context can be collected (GitHub issue #58).
/// </para>
/// <para>
/// <see cref="ConditionalWeakTable{TKey,TValue}"/> has ephemeron semantics, so a cached value that
/// refers back to its own key (property metadata holding <c>PropertyInfo</c> → <c>Type</c>) does
/// not keep the key alive. Values are boxed in <see cref="StrongBox{T}"/> because the table needs
/// reference-type values and several caches store <c>null</c> ("no attribute", "no converter").
/// </para>
/// </remarks>
/// <typeparam name="TValue">The cached value type. May be nullable.</typeparam>
internal sealed class TypeKeyedCache<TValue>
{
    private readonly ConcurrentDictionary<Type, TValue> _strong = new();
    private readonly ConditionalWeakTable<Type, StrongBox<TValue>> _weak = new();

    /// <summary>
    /// Returns the cached value for <paramref name="key"/>, computing it with
    /// <paramref name="factory"/> on first use. As with
    /// <see cref="ConcurrentDictionary{TKey,TValue}.GetOrAdd(TKey, Func{TKey, TValue})"/>, the
    /// factory may run more than once under a race; the first stored value wins.
    /// </summary>
    internal TValue GetOrAdd(Type key, Func<Type, TValue> factory)
    {
        if (!CollectibleTypes.IsCollectible(key))
            return _strong.GetOrAdd(key, factory);

        return _weak.TryGetValue(key, out var box) ? box.Value! : AddWeak(key, factory(key));
    }

    /// <summary>
    /// Returns the cached value for <paramref name="key"/>, computing it with
    /// <paramref name="factory"/> and <paramref name="factoryArgument"/> on first use (avoids a
    /// closure allocation per lookup for factories that need extra state).
    /// </summary>
    internal TValue GetOrAdd<TArg>(Type key, Func<Type, TArg, TValue> factory, TArg factoryArgument)
    {
        if (!CollectibleTypes.IsCollectible(key))
            return _strong.GetOrAdd(key, factory, factoryArgument);

        return _weak.TryGetValue(key, out var box) ? box.Value! : AddWeak(key, factory(key, factoryArgument));
    }

    /// <summary>Removes every entry. Intended for test isolation.</summary>
    internal void Clear()
    {
        _strong.Clear();
        _weak.Clear();
    }

    // Allocates only on a miss. GetValue returns the existing box if another thread won the race.
    private TValue AddWeak(Type key, TValue value) =>
        _weak.GetValue(key, _ => new StrongBox<TValue>(value)).Value!;
}
