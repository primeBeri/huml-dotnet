---
id: TASK-038
title: >-
  Static type caches do not keep collectible AssemblyLoadContexts alive (issue
  #58)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T11:12:06Z'
updated_date: '2026-12-10T11:39:19Z'
labels:
  - caching
  - plugins
  - radkit
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/58
modified_files:
  - src/Huml.Net/Serialization/TypeKeyedCache.cs
  - src/Huml.Net/Serialization/TypePolicyKeyedCache.cs
  - src/Huml.Net/Serialization/CollectibleTypes.cs
  - src/Huml.Net/Serialization/ConverterCache.cs
  - src/Huml.Net/Serialization/EnumNameCache.cs
  - src/Huml.Net/Serialization/PropertyDescriptor.cs
  - src/Huml.Net/Serialization/PolymorphicMetadataCache.cs
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - src/Huml.Net/Versioning/HumlOptions.cs
  - tests/Huml.Net.Tests/Serialization/CollectibleTypeCacheTests.cs
  - tests/Huml.Net.Tests/Serialization/GcSensitiveCollection.cs
  - CHANGELOG.md
priority: medium
type: bug
ordinal: 28000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. Seven Type-keyed caches (ConverterCache.InstanceCache, PropertyDescriptor.Cache, EnumNameCache.Cache, the two PolymorphicMetadataCache dictionaries, HumlDeserializer.IEnumerableInterfaceCache, and each HumlOptions.ConverterResolutionCache) hold strong references. When a host (a Revit add-in loading plug-ins into a collectible AssemblyLoadContext) deserialises into a plug-in type, the type roots the whole load context, so it never unloads: every hot reload leaks a copy and can keep assembly files locked. RadKit currently avoids passing plug-in types to Huml.Net and re-implements binding itself. Preferred fix per the issue is option 1 (weakly keyed caches), which needs no public API and so fits the API freeze; a public ClearCaches() would need a freeze justification.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 After deserialising into and serialising a type from a collectible context (POCO, enum, collection of it, polymorphic base and converter-attributed type), unloading the context lets it be collected, proven by a WeakReference test
- [x] #2 A custom naming policy defined in a collectible context does not root that context
- [x] #3 Caches for non-collectible types keep their current lookup performance (no regression in the allocation tests)
- [x] #4 No public API is added
- [x] #5 CHANGELOG [Unreleased] records the fix
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 dotnet build succeeds with zero warnings (TreatWarningsAsErrors is on; full rebuild to surface cached analyzer results)
- [x] #2 dotnet test green on net8.0 / net9.0 / net10.0
- [x] #3 CHANGELOG.md [Unreleased] section updated for every user-visible change
- [x] #4 Any public API change is additive and justified in writing per docs/internals/api-freeze.md
- [x] #5 New/changed public members have XML docs; tests use AwesomeAssertions (never FluentAssertions)
- [x] #6 New error-or-no-error parse behaviours assessed against .claude/rules/fixture-gaps.md and staged in fixtures/extensions/ when language-agnostic
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Approach: issue option 1 (weakly keyed), implemented as a hybrid so non-collectible types keep today's ConcurrentDictionary fast path. No public API.

1. Two internal cache types (one per file, MA0048):
   - TypeKeyedCache<TValue>: GetOrAdd(Type, factory) / GetOrAdd<TArg>(Type, factory, arg) / TryGetValue-free / Clear. Routes `key.IsCollectible` types to a ConditionalWeakTable<Type, StrongBox<TValue>> (StrongBox because CWT values must be reference types and several caches store null), everything else to ConcurrentDictionary<Type, TValue>.
   - TypePolicyKeyedCache<TValue>: for the (Type, HumlNamingPolicy?) caches (PropertyDescriptor, EnumNameCache). Strong path keyed (Type, policy) as today; weak path when either the type or the policy's runtime type is collectible: CWT<Type, CWT<object policyOrSentinel, StrongBox<TValue>>>, so a plug-in naming policy applied to a host type does not root the plug-in either.
   CWT has ephemeron semantics: a value that references its own key (descriptors hold PropertyInfo -> Type) does not keep the key alive.
2. Swap the seven caches: ConverterCache.InstanceCache, PropertyDescriptor.Cache, EnumNameCache.Cache, PolymorphicMetadataCache x2, HumlDeserializer.IEnumerableInterfaceCache, HumlOptions.ConverterResolutionCache. Existing ClearCache() test hooks keep working via Clear().
3. Test (net8.0+): emit a collectible type with AssemblyBuilder RunAndCollect (Reflection.Emit: POCO with properties incl. an enum and a List of the POCO's enum; a [HumlPolymorphic] base is too heavy to emit — cover polymorphic/converter caches by routing a collectible type through PolymorphicMetadataCache/ConverterCache lookups, which every deserialise performs), Serialize + Deserialize + Populate into it with HumlOptions.Default and a custom collectible naming policy, drop refs in a NoInlining helper, GC loop, assert WeakReference dead. Control test: same flow without the fix would keep it alive (verified by temporarily reverting one cache during development).
4. Re-run HumlSerializerAllocationTests / allocation probes for the non-collectible path.
5. CHANGELOG Fixed entry.

Plan revision during implementation: the first TypePolicyKeyedCache draft nested ConditionalWeakTable<object policyOrSentinel, …> inside the per-type entry. Bisecting with probe tests showed it still leaked for a null policy: a CWT entry is a runtime dependent handle that keeps its value alive while its KEY lives, regardless of whether the table is reachable, and the static NoPolicy sentinel (immortal) -> descriptors -> PropertyInfo -> plug-in Type formed a cycle through GC handles. Final design keys weak tables ONLY on the collectible object itself: (a) neither collectible -> ConcurrentDictionary<(Type, policy)> (unchanged hot path); (b) type collectible -> CWT<Type, ConcurrentDictionary<object policyOrSentinel, V>>; (c) only policy collectible -> CWT<HumlNamingPolicy, ConcurrentDictionary<Type, V>>. Also added CollectibleTypes shim: MemberInfo.IsCollectible is not on the netstandard2.1 reference surface, so that build binds an open-instance delegate to the runtime property once by reflection (verified on a live runtime: binds; string=false; emitted RunAndCollect type=true; List<collectible>=true).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: CollectibleTypeCacheTests compiles a real plug-in with Roslyn (enum, List/IReadOnlyList/Dictionary of it, Nullable enum, [HumlPolymorphic] base + [HumlDerivedType], [HumlConverter] type, custom HumlNamingPolicy), loads it into a collectible AssemblyLoadContext that shares Huml.Net with the default context, round-trips through HumlOptions.Default (whose converter cache lives forever), unloads, and asserts via WeakReference that the context is collected. A second test applies the plug-in's naming policy to a HOST type. Both tests were red before the fix (TDD) and green after. The class runs in a new non-parallel xUnit collection (GcSensitiveCollection) because forced compacting GCs reset other threads' allocation contexts — in one run during development (while the leak still made the GC loop run 20 iterations) LexerAllocationTests failed spuriously; 4/4 subsequent full runs and all final runs green.

Performance (AC #3): the only hot-path addition for ordinary types is the IsCollectible check — measured 1.1 ns/call vs 6.1 ns for the (Type, policy) ConcurrentDictionary lookup it guards (Release, net10); no new allocations (allocation-budget tests green on all TFMs). AC #4: PublicApiAnalyzers build green, no PublicAPI.Unshipped changes — all new types are internal. Final: zero-warning --no-incremental build; 1446/1446 on net8.0/net9.0/net10.0.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #58. All seven static/long-lived Type-keyed caches (PropertyDescriptor, EnumNameCache, ConverterCache instance cache, both PolymorphicMetadataCache tables, the IEnumerable-interface cache, and each HumlOptions.ConverterResolutionCache) now use collectible-aware internal caches: types (and naming policies) from collectible AssemblyLoadContexts are held weakly via ConditionalWeakTable keyed only on the collectible object, while ordinary types keep the existing ConcurrentDictionary fast path (+~1 ns per lookup, no allocations). A Roslyn-compiled plug-in round-tripped through HumlOptions.Default is now collected after Unload (WeakReference test, red before / green after). No public API; netstandard2.1 supported via a reflection-bound IsCollectible shim. Hosts no longer need the 'deserialise to Dictionary and map by hand' workaround.
<!-- SECTION:FINAL_SUMMARY:END -->
