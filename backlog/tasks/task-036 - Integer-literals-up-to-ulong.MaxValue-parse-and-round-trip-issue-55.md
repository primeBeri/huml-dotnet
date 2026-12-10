---
id: TASK-036
title: 'Integer literals up to ulong.MaxValue parse and round-trip (issue #55)'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T11:11:54Z'
updated_date: '2026-12-10T11:26:14Z'
labels:
  - parser
  - deserializer
  - round-trip
  - radkit
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/55
documentation:
  - docs/internals/g3-security-review.md
modified_files:
  - src/Huml.Net/Parser/HumlParser.cs
  - src/Huml.Net/Parser/HumlScalar.cs
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - tests/Huml.Net.Tests/Serialization/UnsignedIntegerRangeTests.cs
  - tests/Huml.Net.Tests/Parser/AuditItemTests.cs
  - tests/Huml.Net.Tests/Parser/LexerParserCorrectnessTests.cs
  - docs/ast-usage.md
  - docs/spec-compliance-report.md
  - CHANGELOG.md
priority: high
type: bug
ordinal: 26000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. The parser rejects any integer literal outside the int64 range, yet the serialiser writes ulong values above long.MaxValue, so a ulong property or dictionary value produces a document the library cannot read. HUML v0.2 gives integers no range, so the int64 cap is an implementation choice; the serialiser and parser must agree. The G3 audit's intent for base-prefixed literals (0xFFFFFFFFFFFFFFFF must never silently wrap to -1) must be preserved. TASK-005 covers the narrowing direction (lossy coercions, decimal.MaxValue); this task is the widening direction only.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Positive decimal and base-prefixed literals in (long.MaxValue, ulong.MaxValue] parse; values that fit in long still parse as long
- [x] #2 Literals above ulong.MaxValue or below long.MinValue still throw HumlParseException naming the supported range
- [x] #3 No literal ever wraps silently (0xFFFFFFFFFFFFFFFF reads as 18446744073709551615, never -1)
- [x] #4 A ulong property, a ulong? property and an untyped object value round-trip ulong.MaxValue
- [x] #5 Coercing an out-of-long-range literal into a narrower integral type throws HumlDeserializeException, not OverflowException or InvalidCastException
- [x] #6 HumlScalar XML docs state that Integer values are long, or ulong when they do not fit in long
- [x] #7 CHANGELOG [Unreleased] records the behaviour change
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
Decision: issue option 1 (widen the parser to ulong) rather than option 2 (serialiser refuses / stringifies), because ulong is a first-class CLR type users bind to and HUML v0.2 sets no integer range.
1. HumlParser.ParseInt returns object: long when the literal fits, ulong for positive values in (long.MaxValue, ulong.MaxValue]. Decimal path: long.TryParse first, then ulong.Parse for unsigned. Base-prefixed path: keep the unsigned-magnitude parse; positive magnitudes > long.MaxValue become ulong (no wrap). Overflow message names the range (int64, or uint64 for positive values).
2. HumlDeserializer.CoerceScalar Integer branch: if Value is ulong, return it for ulong/object, checked-convert for other integral types (OverflowException -> HumlDeserializeException via existing catch), Convert.ChangeType for decimal/double/float. Enum branch: Enum.ToObject with the ulong.
3. Update tests that pinned the int64 ceiling (AuditItemTests.Base_prefixed_literal_exceeding_int64_throws, LexerParserCorrectnessTests Cr03 decimal overflow): keep the anti-wrap intent, move the overflow boundary to 2^64.
4. HumlScalar XML doc: Integer -> long, or ulong when it does not fit in long.
5. Fixture-gap rule: integer range is implementation-defined (spec sets none), so not a language-agnostic fixture.
6. CHANGELOG (Changed/Fixed).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented issue option 1. HumlParser.ParseInt now returns object: boxed long when the value fits, boxed ulong for positive values in (long.MaxValue, ulong.MaxValue]; decimal path parses negatives with long.Parse and non-negatives with ulong.Parse(NumberStyles.None); base-prefixed path keeps the unsigned-magnitude parse (no wrap). Overflow message now names the range "-9223372036854775808 to 18446744073709551615". CoerceScalar: Integer with ulong value returns as-is for ulong, else Convert.ChangeType (widens into decimal/double/float/object; OverflowException for narrower integrals -> HumlDeserializeException via existing catch); enum branch uses Enum.ToObject(Type, ulong). Existing tests that pinned the int64 ceiling were updated, keeping the G3 anti-wrap intent: AuditItemTests now asserts 0xFFFF…/0x8000…/0o17…/0b1×64 read their true ulong magnitude (never -1) and added explicit overflow cases at 2^64 and below long.MinValue; LexerParserCorrectnessTests Cr03 overflow literal moved to 99999999999999999999. Public-AST impact (documented in CHANGELOG 'Changed' and docs/ast-usage.md): HumlScalar.Value for Integer can be ulong. Fixture-gap rule: integer range is implementation-defined (spec sets none) -> not deterministic across implementations -> not a fixture gap. TASK-005 still owns the narrowing direction and decimal.MaxValue (> ulong.MaxValue, still rejected).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #55. The serialiser wrote ulong values above long.MaxValue but the parser rejected them (int64 cap), so the library could not read its own output. The supported integer range is now long.MinValue..ulong.MaxValue: values that fit in long stay long, larger positive values parse as ulong; nothing ever wraps; out-of-range still throws HumlParseException naming the range; coercing a too-large value into a narrower integral type throws HumlDeserializeException. Behaviour change for AST consumers (Integer Value may be ulong) documented. Tests: UnsignedIntegerRangeTests (24 cases) + updated G3 audit tests. Full suite green net8/9/10. Follow-up remains TASK-005 (lossy narrowing policy, decimal.MaxValue).
<!-- SECTION:FINAL_SUMMARY:END -->
