---
id: TASK-034
title: >-
  Empty root object, dictionary or list serialises to a document Deserialize can
  read (issue #53)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T11:11:43Z'
updated_date: '2026-12-10T11:25:59Z'
labels:
  - serializer
  - round-trip
  - radkit
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/53
modified_files:
  - src/Huml.Net/Serialization/HumlSerializerImpl.cs
  - tests/Huml.Net.Tests/Serialization/RootEmptyRoundTripTests.cs
  - tests/Huml.Net.Tests/Serialization/ScalarSourceGenParityTests.cs
  - tests/Huml.Net.Tests/Serialization/SGEmptyDto.cs
  - tests/Huml.Net.Tests/Serialization/SGScalarContext.cs
  - CHANGELOG.md
priority: high
type: bug
ordinal: 24000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. Serialising an empty dictionary, an empty list, or a POCO with no emitted members at the root writes only the `%HUML v0.2.0` header. The parser rejects a header-only document ("Empty document is not valid", per HUML v0.2 *Document root*: an empty document is undefined), so the library cannot read its own output. A settings class whose values are all defaults (e.g. with OmitIfDefault / WhenWritingDefault) hits this in practice. Nested empties already emit `:: {}` / `:: []`; the root path has no equivalent. HUML v0.2 defines root `{}` and `[]` as the empty dict and empty list, so the fix needs no spec drift.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Serialize of an empty Dictionary<string, object?> at the root emits `{}` after the header and Deserialize round-trips it to an empty dictionary
- [x] #2 Serialize of an empty List<object?> and an empty array at the root emits `[]` and round-trips
- [x] #3 Serialize of a POCO with no members, and of a POCO whose members are all omitted by ignore conditions, emits `{}` and round-trips
- [x] #4 Root-level values handled by a user converter are not altered by the fallback
- [x] #5 Reflection and source-generated serialise paths behave the same
- [x] #6 CHANGELOG [Unreleased] records the fix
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
1. Tests first (new tests/Huml.Net.Tests/Serialization/RadKitIssueRegressionTests.cs or a dedicated RootEmptyRoundTripTests.cs): empty Dictionary, List, array, member-less POCO, all-omitted POCO (OmitIfDefault), each Serialize -> expect `%HUML v0.2.0\n{}\n` / `[]\n` -> Deserialize round-trips; source-gen context variant.
2. Fix in HumlSerializerImpl.Serialize (both overloads, which duplicate the header logic): record sb.Length after the header; after SerializeValue, if nothing was written and no converter handles the root runtime type, append `[]` for non-dictionary IEnumerable and `{}` otherwise, plus newline. Extract a shared helper to avoid duplicating the check in both overloads.
3. Converter-handled roots are left alone (AC #4).
4. CHANGELOG [Unreleased] Fixed entry.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented as planned: new HumlSerializerImpl.SerializeRoot(sb, value, options, declaredType) shared by both Serialize overloads. Records sb.Length before the body; if nothing was written and no converter handles the root runtime type, appends `[]\n` for `IEnumerable and not IDictionary`, otherwise `{}\n`. Converter-written roots are left untouched (pinned by Root_value_written_by_a_converter_is_not_altered). Source-gen path shares SerializeRoot (pinned by ScalarSourceGenParityTests.Empty_source_generated_root_writes_empty_signifier_and_round_trips with an empty [HumlSerializable] DTO). Fixture-gap rule: root `{}`/`[]` parsing is already covered upstream (fixtures/v0.2/assertions/mixed.json root_empty_dict / root_empty_list) — no extension fixtures needed. Verified: zero-warning --no-incremental build; 1446/1446 green on net8.0, net9.0, net10.0.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #53. Serialising an empty dictionary, empty collection, or a POCO with no emitted members at the document root wrote only the `%HUML` header, which the parser rejects as an empty document, so the library could not read its own output. The root path now emits the HUML v0.2 empty signifier (`{}` / `[]`) exactly as nested empties already did; converter-written roots are unchanged. No public API change; no spec drift (v0.2 defines root `{}`/`[]`). Tests: RootEmptyRoundTripTests (8) + source-gen parity test. Full suite green on all three TFMs.
<!-- SECTION:FINAL_SUMMARY:END -->
