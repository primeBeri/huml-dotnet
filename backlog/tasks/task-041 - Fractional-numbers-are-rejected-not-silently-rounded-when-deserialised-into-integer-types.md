---
id: TASK-041
title: >-
  Fractional numbers are rejected, not silently rounded, when deserialised into
  integer types
status: To Do
assignee: []
created_date: '2026-12-10T21:10:07Z'
labels:
  - deserialisation
  - data-loss
  - behaviour-change
milestone: m-1
dependencies: []
references:
  - TASK-040
  - https://github.com/primeBeri/huml-dotnet/issues/63
documentation:
  - docs/number-handling.md
  - docs/versioning.md
  - docs/error-handling.md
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
- [ ] #1 A float with a fractional part (e.g. 1.5, -0.5, 1.9) deserialised into any integral type, including its Nullable<T> form, throws HumlDeserializeException instead of producing a rounded value
- [ ] #2 The error names the value and the integral target type in the TASK-040 format, and preserves any underlying .NET exception as InnerException
- [ ] #3 A float outside the target type's range (e.g. -0.5 into byte, 1e20 into int) throws rather than wrapping or clamping
- [ ] #4 The policy for whole-valued floats (1.0, 1e3, -0.0) is decided, recorded in this task with the STJ comparison, and covered by tests either way
- [ ] #5 Floats into float, double, decimal and object targets are unaffected
- [ ] #6 Collection elements, dictionary values and constructor parameters follow the same rule as properties
- [ ] #7 The target release (0.2.x vs 0.3.0) is decided against docs/versioning.md and recorded in this task
- [ ] #8 docs/number-handling.md describes the rule, and CHANGELOG [Unreleased] lists it as a behaviour change
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 dotnet build succeeds with zero warnings (TreatWarningsAsErrors is on; full rebuild to surface cached analyzer results)
- [ ] #2 dotnet test green on net8.0 / net9.0 / net10.0
- [ ] #3 CHANGELOG.md [Unreleased] section updated for every user-visible change
- [ ] #4 Any public API change is additive and justified in writing per docs/internals/api-freeze.md
- [ ] #5 New/changed public members have XML docs; tests use AwesomeAssertions (never FluentAssertions)
- [ ] #6 New error-or-no-error parse behaviours assessed against .claude/rules/fixture-gaps.md and staged in fixtures/extensions/ when language-agnostic
<!-- DOD:END -->
