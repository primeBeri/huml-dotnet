#if NETSTANDARD2_1
using System.Reflection;
#endif

namespace Huml.Net.Serialization;

/// <summary>
/// Answers "does this type come from a collectible <c>AssemblyLoadContext</c>?" on every target
/// framework, for the collectible-aware caches (<see cref="TypeKeyedCache{TValue}"/>,
/// <see cref="TypePolicyKeyedCache{TValue}"/>).
/// </summary>
/// <remarks>
/// <c>MemberInfo.IsCollectible</c> exists on every runtime that supports collectible load contexts
/// (.NET Core 3.0+), but it is not part of the <c>netstandard2.1</c> reference surface. The
/// <c>netstandard2.1</c> build therefore binds to the runtime's property once, by reflection; on a
/// runtime without it (no collectible contexts) every type is treated as non-collectible, which is
/// exactly true there.
/// </remarks>
internal static class CollectibleTypes
{
#if NETSTANDARD2_1
    private static readonly Func<MemberInfo, bool>? IsCollectibleAccessor = CreateAccessor();

    private static Func<MemberInfo, bool>? CreateAccessor()
    {
        var getter = typeof(MemberInfo).GetProperty("IsCollectible", BindingFlags.Public | BindingFlags.Instance)?.GetMethod;
        // Open-instance delegate over a virtual getter: dispatches to RuntimeType's override.
        return getter is null ? null : (Func<MemberInfo, bool>)getter.CreateDelegate(typeof(Func<MemberInfo, bool>));
    }

    /// <summary>Returns <c>true</c> when <paramref name="type"/> belongs to a collectible assembly.</summary>
    internal static bool IsCollectible(Type type) => IsCollectibleAccessor?.Invoke(type) ?? false;
#else
    /// <summary>Returns <c>true</c> when <paramref name="type"/> belongs to a collectible assembly.</summary>
    internal static bool IsCollectible(Type type) => type.IsCollectible;
#endif
}
