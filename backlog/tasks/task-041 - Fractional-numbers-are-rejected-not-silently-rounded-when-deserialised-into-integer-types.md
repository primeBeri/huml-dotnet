---
id: TASK-041
title: >-
  Fractional numbers are rejected, not silently rounded, when deserialised into
  integer types
status: Done
assignee:
  - Claude
created_date: '2026-12-10T21:10:07Z'
updated_date: '2026-12-17T10:35:21Z'
labels:
  - deserialisation
  - data-loss
  - behaviour-change
  - 0.2.0
milestone: m-0
dependencies: []
references:
  - TASK-040
  - https://github.com/primeBeri/huml-dotnet/issues/63
documentation:
  - docs/number-handling.md
  - docs/versioning.md
  - docs/error-handling.md
modified_files:
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - tests/Huml.Net.Tests/Serialization/FloatIntoIntegerTests.cs
  - docs/number-handling.md
  - CHANGELOG.md
priority: medium
type: bug
ordinal: 31000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while reviewing issue #63 (TASK-040), 2026-12-10. A HUML float scalar deserialised into an integral property (int, long, short, byte, sbyte, uint, ulong, ushort) is silently rounded instead of rejected, so a config author's typo or a misunderstanding of units loads as a different number with no error. Verified against the BCL conversion the deserialiser uses for ScalarKind.Float (Convert.ChangeType): `1.5` -> 2, `2.5` -> 2 (round-half-to-even, so even the rounding is surprising), `1.9` -> 2, and `-0.5` into a `byte` -> 0 with no error although the value is out of range. No existing test pins the current behaviour.

System.Text.Json, which this library mirrors, is believed to reject a non-integral number for an integral target; the implementer should confirm STJ's exact behaviour (including for whole-valued literals such as `1.0` or `1e3`) before deciding the HUML policy.

This is a behaviour change: documents that load today (with a rounded value) would start throwing. docs/versioning.md governs whether that is acceptable on the 0.2.x line or needs 0.3.0; record the decision in the task. Errors should use the value-naming format introduced by TASK-040 (`Cannot convert 1.5 to 'Int32'.`).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A float with a fractional part (e.g. 1.5, -0.5, 1.9) deserialised into any integral type, including its Nullable<T> form, throws HumlDeserializeException instead of producing a rounded value
- [x] #2 The error names the value and the integral target type in the TASK-040 format, and preserves any underlying .NET exception as InnerException
- [x] #3 A float outside the target type's range (e.g. -0.5 into byte, 1e20 into int) throws rather than wrapping or clamping
- [x] #4 The policy for whole-valued floats (1.0, 1e3, -0.0) is decided, recorded in this task with the STJ comparison, and covered by tests either way
- [x] #5 Floats into float, double, decimal and object targets are unaffected
- [x] #6 Collection elements, dictionary values and constructor parameters follow the same rule as properties
- [x] #7 The target release (0.2.x vs 0.3.0) is decided against docs/versioning.md and recorded in this task
- [x] #8 docs/number-handling.md describes the rule, and CHANGELOG [Unreleased] lists it as a behaviour change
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
Branch fix/float-into-integer from origin/main (PR separate from release PR #66; after merge, rebase release/0.2.0 and fold the CHANGELOG entry into [0.2.0]).

Research findings:
- Single choke point: HumlDeserializer.CoerceScalar `case ScalarKind.Float` -> Convert.ChangeType. The source generator emits no conversion code, so properties, ctor params, list elements and dictionary values on both the reflection and source-gen paths all route here.
- Enums never reach this case (handled earlier, and Float into enum already throws). char/IntPtr/BigInteger already throw InvalidCastException. decimal/double/float/object are unaffected.
- The lexer makes a Float token whenever the literal has '.' or e/E, so 1e3 is a Float.

Steps:
1. In `case ScalarKind.Float`: if IsIntegralType(underlying) (int, long, short, byte, sbyte, uint, ulong, ushort), throw HumlDeserializeException `Cannot convert {value} to '{T}'. Integer types need an integer literal, without a decimal point or exponent.` using ErrorValueFormatter. There is no BCL exception here, so no InnerException.
2. Tests (new FloatIntoIntegerTests): 1.5/2.5/1.9/-0.5/1.0/1e3/-0.0/1e20 into int, plus each integral type; Nullable<int>; List<int> element; Dictionary<string,int> value; ctor parameter (record); a source-gen context type; float/double/decimal/object unaffected (1.5 reads); integer literal into int still works; quoted "1.5"/"1.0" with AllowReadingFromString still throws (parity).
3. Docs: number-handling.md rule; CHANGELOG [Unreleased] under Changed (behaviour change, with before/after).
4. Fixture-gaps: deserialiser-only, no parse change -> N/A.
5. Full rebuild with zero warnings; tests on all TFMs; examples repo against a 0.0.0-source pack.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-17 implementation (branch fix/float-into-integer from origin/main b415ebe).
- CoerceScalar `case ScalarKind.Float`: if IsIntegralType(underlying), throw `Cannot convert {value} to '{T}'. Integer types need an integer literal, without a decimal point or exponent.` New IsIntegralType helper; IsNumericType now reuses it.
- AC #2: there is no BCL exception on this path (the check runs before Convert.ChangeType), so there is no InnerException to preserve; the message uses the TASK-040 format.
- AC #3: under the reject-all policy, out-of-range floats (1e20) are rejected by the same rule.
- DoD #4: no public API change (internal helper only).
- DoD #6: deserialiser-only, no parse behaviour change -> nothing for fixtures/extensions/.
- Evidence: zero-warning full rebuild; 1526/1526 tests on net8/9/10 (1497 + 29 new). Red-before-green: with the fix stashed, 24 of 29 new tests fail; the 5 that pass are the unchanged-behaviour checks. All 13 examples pass against a 0.0.0-source pack of the branch (packages removed afterwards).
- Release: the CHANGELOG entry is under [Unreleased] on main. After this PR merges, rebase release/0.2.0 (PR #66) onto main and fold it into [0.2.0], and add it to the 0.2.0 release notes.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-17T10:28:58Z

---

**Decision 2026-12-17 (Richard): fix now, in 0.2.0, before stable.** A breaking change is acceptable now because there is no stable release and no external users yet; after 0.2.0 it would have to wait for 0.3.0. This resolves AC #7. The 0.2.0 release (PR #66) is paused until this lands.

---

created: 2026-12-17T10:33:07Z

---

**STJ comparison (measured 2026-12-17, .NET 10, JsonSerializer.Deserialize<T>):** for int, byte and long, every non-integer literal throws JsonException: 1.0, 1.5, 2.5, 1e3, 1E+3, -0.0, -0.5, 1e20. decimal accepts all of them. Only `1` reads into the integer types.

**Decision 2026-12-17 (Richard): reject all floats (STJ parity).** Any HUML Float scalar (a literal with '.' or an exponent) into an integral target throws, including the whole-valued 1.0, 1e3 and -0.0. This matches the quoted path, where "1.0" into int already throws FormatException. Resolves AC #4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A HUML float literal deserialised into an integer type now throws instead of being silently rounded. Before, 1.5 and 2.5 both became 2, and -0.5 became a byte 0.

- Policy (Richard, 2026-12-17): reject all floats, including the whole-valued 1.0, 1e3 and -0.0. This matches System.Text.Json, measured on .NET 10, and the quoted path under AllowReadingFromString.
- One check in HumlDeserializer.CoerceScalar covers properties, ctor parameters, list elements, dictionary values, root scalars and the source-generated path. float, double, decimal and object targets are unchanged.
- Error: `Cannot convert 1.5 to 'Int32'. Integer types need an integer literal, without a decimal point or exponent.`
- 29 new tests (FloatIntoIntegerTests); docs/number-handling.md has a new section; CHANGELOG lists it as a breaking change under Changed.
- Verified: zero-warning rebuild; 1526/1526 on net8/9/10; 24 new tests fail without the fix; all 13 examples pass.

Breaking change, deliberately shipped in 0.2.0 before stable. Upgrade path: write integer values without a decimal point.
<!-- SECTION:FINAL_SUMMARY:END -->
