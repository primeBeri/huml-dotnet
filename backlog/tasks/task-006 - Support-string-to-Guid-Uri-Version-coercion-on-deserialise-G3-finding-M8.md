---
id: TASK-006
title: Support string-to-Guid/Uri/Version coercion on deserialise (G3 finding M8)
status: Done
assignee:
  - '@claude'
created_date: '2026-06-12T23:28:00Z'
updated_date: '2026-12-10T11:39:19Z'
labels:
  - deserializer
  - serializer
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/57
documentation:
  - docs/internals/g3-security-review.md
  - docs/date-time.md
modified_files:
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - src/Huml.Net/Serialization/HumlSerializerImpl.cs
  - tests/Huml.Net.Tests/Serialization/StringBackedScalarTests.cs
  - tests/Huml.Net.Tests/Serialization/ScalarSourceGenParityTests.cs
  - tests/Huml.Net.Tests/Serialization/SGScalarDto.cs
  - tests/Huml.Net.Tests/Serialization/SGScalarContext.cs
  - docs/date-time.md
  - docs/custom-converters.md
  - CHANGELOG.md
priority: medium
ordinal: 2000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from the G3 review (docs/internals/g3-security-review.md, M8): deserialising a HUML string scalar into Guid fails because Guid is not IConvertible and the coercion path only uses Convert.ChangeType; a code comment claimed Guid support existed (comment was corrected during G3, behaviour was not added). Add first-class string→Guid, string→Uri, and string→Version handling in the deserialiser's scalar coercion (mirroring how DateTime/DateTimeOffset/TimeSpan/DateOnly/TimeOnly already get dedicated handling per docs/date-time.md), plus the corresponding serialise direction so the types round-trip. Additive behaviour — safe for a 0.2.x line.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Guid, Uri, and Version properties round-trip through Serialize then Deserialize
- [x] #2 Nullable variants (Guid?, etc.) and these types as collection elements and dictionary values work (non-string dictionary KEYS are TASK-024's scope)
- [x] #3 A malformed value (e.g. not-a-guid) throws HumlDeserializeException naming the target type, not a raw FormatException
- [x] #4 Source-generated path handles the three types the same as the reflection path
- [x] #5 Docs mention the supported scalar types (extend docs/date-time.md or the attributes/types reference)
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
Now tracked by GitHub issue #57 (raised from RadKit on 0.2.0-rc.1). No public API needed — internal coercion only.
1. Tests: Guid/Guid?/Uri/Version properties round-trip; List<Guid>, Dictionary<string, Guid> values; malformed Guid/Version -> HumlDeserializeException naming the target type, key and line; relative and absolute Uri; source-gen context parity.
2. Deserialise: in CoerceScalar's String branch add Guid.Parse, new Uri(raw, UriKind.RelativeOrAbsolute) (UriFormatException is a FormatException subclass -> caught), Version.Parse (ArgumentException/FormatException/OverflowException -> wrap). Fix the misleading comment that claimed string->Guid passed through.
3. Serialise: Guid ("D"), Uri (OriginalString), Version (ToString()) emitted as quoted strings; treat them as scalars in IsScalarValue so they never take the POCO path. Check what they serialise as today first.
4. AC #2 'as dictionary keys': non-string dictionary keys are TASK-024's scope; this task covers Guid/Uri/Version as dictionary values and collection elements. Record that narrowing on the task.
5. docs/date-time.md (or a types reference) lists the supported string-backed scalar types. CHANGELOG.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Scope note on AC #2: the original wording included 'as dictionary keys'. Huml.Net supports only string-keyed dictionaries today; non-string keys (int, enum, Guid) are tracked as a whole by TASK-024, so Guid keys belong there. AC #2 was reworded to state that boundary explicitly; collection elements and dictionary VALUES are implemented and tested.

Implementation: deserialise — CoerceScalar String branch gains Guid.Parse, new Uri(raw, UriKind.RelativeOrAbsolute), Version.Parse; UriFormatException is a FormatException (existing catch); Version's ArgumentException is translated by a new `catch (ArgumentException) when (underlying == typeof(Version))`. Removed the misleading comment that claimed string->Guid passed through ChangeType. Serialise — Guid ("D"), Uri (OriginalString, escaped), Version (ToString()) emitted as quoted strings, and added to IsScalarValue so they use `key: value` (previously the POCO path: Guid wrote `id:: {}`, Uri dumped every getter). User converters still win (converter dispatch precedes these branches). Verified: StringBackedScalarTests (22 cases) + ScalarSourceGenParityTests; full suite green net8/9/10.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixes GitHub #57 (G3 finding M8). Guid, Uri and Version are now built-in scalars: written as quoted strings (Guid \"D\", Uri OriginalString, Version ToString()) and read back from string scalars, including Guid?, collection elements and dictionary values, on both reflection and source-generated paths. Malformed values throw HumlDeserializeException naming key, line and type. Previously all three took the POCO path and could not round-trip. No public API change. Non-string dictionary keys remain TASK-024.
<!-- SECTION:FINAL_SUMMARY:END -->
