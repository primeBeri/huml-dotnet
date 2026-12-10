---
id: TASK-037
title: >-
  Date and time types read hand-written ISO 8601, not only the exact round-trip
  format (issue #56)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T11:12:00Z'
updated_date: '2026-12-10T11:26:22Z'
labels:
  - deserializer
  - radkit
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/56
documentation:
  - docs/date-time.md
modified_files:
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - tests/Huml.Net.Tests/Serialization/DateTimeLenientReadTests.cs
  - docs/date-time.md
  - CHANGELOG.md
priority: medium
type: bug
ordinal: 27000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. DateTime, DateTimeOffset, TimeOnly and TimeSpan deserialise only from the exact format the serialiser writes (round-trip "O" with seven fractional digits, "HH:mm:ss.FFFFFFF", "c"). HUML is written by hand, and a config author writes 2026-12-10T10:00:00Z, which currently fails with a message suggesting the value is not a date at all. Writing stays on the round-trip formats; only reading widens. Reading must stay culture-invariant and must not start accepting ambiguous locale formats (e.g. 10/12/2026).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 DateTimeOffset and DateTime accept ISO 8601 with or without fractional seconds, with Z, with a numeric offset, and (DateTime only) with no offset
- [x] #2 TimeOnly accepts HH:mm and HH:mm:ss with or without fractional seconds; TimeSpan accepts the invariant constant and general forms
- [x] #3 Locale-dependent forms such as 10/12/2026 are still rejected
- [x] #4 The deserialisation error for an unreadable date names the accepted forms
- [x] #5 Serialised output is unchanged (round-trip formats)
- [x] #6 docs/date-time.md documents the accepted input forms
- [x] #7 CHANGELOG [Unreleased] records the fix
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
Approach: ParseExact over an explicit, invariant list of ISO 8601 forms (not culture Parse), so locale forms like 10/12/2026 stay rejected.
1. Tests: DateTimeOffset/DateTime from `2026-12-10T10:00:00Z`, `+00:00`/`+01:00` offsets, with and without fractional seconds (1-7 digits), minutes-only `2026-12-10T10:00Z`; DateTime with no offset -> Unspecified kind, with Z -> Utc; TimeOnly `10:00`, `10:00:00`, `10:00:00.5`; TimeSpan `1.02:03:04`, `02:03:04`, `00:00:01.5`; rejection of `10/12/2026` with a message listing accepted forms; serialised output unchanged.
2. HumlDeserializer: private static readonly format arrays (DateTimeFormats, DateTimeOffsetFormats, TimeOnlyFormats) using `FFFFFFF` (optional fraction) and `K`/`zzz`/`Z` variants; TimeSpan: ParseExact with ["c", "g"] invariant. FormatException -> HumlDeserializeException naming the accepted forms.
3. docs/date-time.md: 'Accepted input forms' section.
4. CHANGELOG.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented as planned with TryParseExact over explicit invariant format lists (static readonly arrays in HumlDeserializer): DateTime {yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK, yyyy-MM-dd'T'HH:mmK, yyyy-MM-dd} with RoundtripKind; DateTimeOffset {…FFFFFFFzzz, …FFFFFFF'Z', …HH:mmzzz, …HH:mm'Z'} with AssumeUniversal (applies only to the literal-Z forms); TimeSpan {c, g}; TimeOnly {HH:mm:ss.FFFFFFF, HH:mm}. `FFFFFFF` makes the fraction and its '.' optional (0–7 digits). Each list contains the serialiser's round-trip format, so existing output still reads. Decision: DateTimeOffset WITHOUT an offset stays rejected — accepting it would stamp the machine's local offset, so one file would mean different instants on different machines (pinned by DateTimeOffset_without_offset_is_rejected). Errors use new DateTimeFormatError: "Cannot convert \"raw\" to 'T'. Accepted ISO 8601 forms: …" with key/line/column. DateOnly unchanged (already ISO). Verified: DateTimeLenientReadTests (35 cases incl. locale rejections 10/12/2026, '10 December 2026', 12-hour TimeOnly) + source-gen parity (At: "2026-12-10T10:00:00Z"); full suite green net8/9/10.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #56. DateTime, DateTimeOffset, TimeOnly and TimeSpan now read the ISO 8601 forms people write by hand (with/without fractional seconds, Z or ±hh:mm, minutes-only, DateTime date-only; TimeOnly HH:mm; TimeSpan c and g), not only the exact round-trip format. Reading stays culture-invariant (locale forms rejected), DateTimeOffset still requires an offset, errors list the accepted forms, and serialised output is unchanged. docs/date-time.md gains an 'Accepted input forms' section. No public API change.
<!-- SECTION:FINAL_SUMMARY:END -->
