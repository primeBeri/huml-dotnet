---
id: TASK-035
title: >-
  nan, inf and -inf deserialise into untyped (object) targets and extension data
  (issue #54)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T11:11:48Z'
updated_date: '2026-12-10T11:26:05Z'
labels:
  - deserializer
  - round-trip
  - radkit
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/54
modified_files:
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - tests/Huml.Net.Tests/Serialization/SpecialFloatUntypedTests.cs
  - tests/Huml.Net.Tests/Serialization/ScalarSourceGenParityTests.cs
  - CHANGELOG.md
priority: high
type: bug
ordinal: 25000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. Special float literals deserialise into typed double/float targets but throw "Cannot convert NaN to type 'Object'" for an `object` target, including values inside Dictionary<string, object?> and List<object?>. Untyped trees are how schema-less documents and unknown keys are read, so a single nan anywhere makes the whole document unreadable, and Serialize(new Dictionary<string, object?> { ["x"] = double.NaN }) cannot round-trip. Separately, [HumlExtensionData] Dictionary<string, object?> captures the raw token string ("nan", "+inf") rather than a double, so a special float silently becomes a string on re-serialisation.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 nan, inf, +inf and -inf deserialise into an object target as double.NaN, double.PositiveInfinity and double.NegativeInfinity
- [x] #2 Dictionary<string, object?> and List<object?> containing special floats round-trip through Serialize then Deserialize
- [x] #3 Extension-data Dictionary<string, object?> captures special floats as double values, and they re-serialise as nan/inf literals
- [x] #4 Typed double/float/nullable behaviour is unchanged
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
1. Tests: Deserialize<object>/Dictionary<string, object?>/List<object?> with nan, inf, +inf, -inf; round-trip of Dictionary with double.NaN/±Infinity; extension-data Dictionary<string, object?> capture yields double and re-serialises as nan/+inf/-inf.
2. HumlDeserializer.CoerceScalar NaN/Inf branches: treat `object` target like double (return double.NaN / ±Infinity). Factor the Inf sign parsing into a small helper shared with CoerceExtensionValue.
3. CoerceExtensionValue: map NaN/Inf scalars to doubles instead of the raw token string.
4. CHANGELOG.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented as planned. CoerceScalar NaN/Inf branches treat an `object` target like `double`. New helper IsNegativeInfinity(HumlScalar) shared with CoerceExtensionValue, which now materialises NaN/Inf scalars as doubles (previously the raw token string, which re-serialised as a quoted "nan" — a silent type change on extension-data round-trip). AST HumlScalar.Value for NaN/Inf is unchanged (still the raw token string) so AST consumers are unaffected. Not a fixture gap (.NET value semantics). Verified: SpecialFloatUntypedTests (10 cases) + source-gen parity (Any: nan -> double.NaN on both paths); full suite green net8/9/10.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #54. `nan`, `inf`, `+inf`, `-inf` now deserialise into untyped `object` targets (including values in Dictionary<string, object?> and List<object?>) as double.NaN / ±Infinity instead of throwing, so untyped trees round-trip. Extension-data Dictionary<string, object?> also captures them as doubles and re-emits nan/inf literals. Typed double/float/nullable behaviour unchanged; int target still throws. No public API change.
<!-- SECTION:FINAL_SUMMARY:END -->
