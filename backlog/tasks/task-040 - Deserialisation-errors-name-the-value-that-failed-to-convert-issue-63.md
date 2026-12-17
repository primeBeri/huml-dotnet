---
id: TASK-040
title: 'Deserialisation errors name the value that failed to convert (issue #63)'
status: Done
assignee:
  - Claude
created_date: '2026-12-10T12:26:21Z'
updated_date: '2026-12-17T09:53:48Z'
labels:
  - diagnostics
  - radkit
  - public-api
  - 0.2.0
milestone: m-0
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/63
  - https://github.com/primeBeri/huml-dotnet/issues/57
  - TASK-039
documentation:
  - docs/internals/api-freeze.md
  - docs/versioning.md
modified_files:
  - src/Huml.Net/Serialization/ErrorValueFormatter.cs
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - src/Huml.Net/Exceptions/HumlDeserializeException.cs
  - src/Huml.Net/PublicAPI/net/PublicAPI.Unshipped.txt
  - src/Huml.Net/PublicAPI/netstandard2.1/PublicAPI.Unshipped.txt
  - tests/Huml.Net.Tests/Serialization/CoercionErrorMessageTests.cs
  - tests/Huml.Net.Tests/Serialization/ErrorValueFormatterTests.cs
  - tests/Huml.Net.Tests/Exceptions/HumlDeserializeExceptionTests.cs
  - tests/Huml.Net.Tests/Serialization/StringBackedScalarTests.cs
  - docs/error-handling.md
  - docs/date-time.md
  - CHANGELOG.md
priority: medium
type: enhancement
ordinal: 30000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.2 (issue #63). When a scalar cannot be converted to its target type (Guid, Uri, Version, DateOnly, integer overflow, NaN/Inf into a non-float, etc.) the HumlDeserializeException names the key and line but not the value, e.g. `Key 'guid': Cannot convert String to 'Guid': Unrecognized Guid format.` These messages are often shown to someone other than the developer (a host app's error dialog, a log a user sends in), and the value is what makes them actionable. A consumer keeps a custom Guid converter only because its error names the value.

Review findings (2026-12-10) that widen the scope beyond the issue text:
- Nullable targets name the wrong type: a `Guid?` property reports `'Nullable`1'`. An existing test row (StringBackedScalarTests, MaybeId) only passes because .NET's own exception text happens to contain "Guid".
- Some .NET exception texts already contain the value (DateOnly, and string-to-number on .NET 8+ but not netstandard2.1), so naively adding the value would print it twice, untruncated.
- The original .NET exception is discarded; there is no HumlDeserializeException constructor taking key/line/column AND an inner exception. Adding one is additive public API, so this targets 0.2.1 (Richard's decision for #59/TASK-039 sets the precedent that additive API goes on 0.2.1, not the 0.2.0 rc line).
- DateOnly fails through the generic path, while DateTime/DateTimeOffset/TimeSpan/TimeOnly list their accepted ISO 8601 forms.
- Values that already appear in messages (enum name, date/time errors) are not truncated, so a multi-line string floods the message today.
- Privacy: System.Text.Json deliberately omits values from its errors; config values can be secrets. Enum and date/time errors already include values, so the precedent is set; the CHANGELOG must call the change out.

Related: TASK-039 (converter read context) wants converter errors to name key/line the way built-in errors do; any value-formatting helper should be reusable there.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every scalar coercion error names the offending value: strings quoted, other scalars rendered invariantly
- [x] #2 Values longer than 80 characters are truncated with an ellipsis, and newlines/control characters are escaped so the message stays on one line
- [x] #3 The value appears at most once in any coercion error message, on every target framework
- [x] #4 Errors for a Nullable<T> target name the underlying type (e.g. 'Guid'), never 'Nullable`1'
- [x] #5 The original .NET exception is preserved as InnerException on coercion errors
- [x] #6 A malformed DateOnly value reports the accepted ISO 8601 form, like the other date/time types
- [x] #7 Tests cover Guid, Uri, Version, DateOnly, integer overflow, NaN/Inf, non-string enum, string-to-numeric gate, a >80-character value and a multi-line value, and assert the type name with its quotes
- [x] #8 Any public API addition is baselined in PublicAPI.Unshipped.txt (both TFMs) with a freeze justification
- [x] #9 CHANGELOG [Unreleased] describes the new message format and notes that values now appear in error messages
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
Branch: feat/issue-63-coercion-error-values.

1. New internal helper `ErrorValueFormatter` (src/Huml.Net/Serialization/ErrorValueFormatter.cs, one type per file for MA0048), reusable later by TASK-039:
   - `Format(HumlScalar)`: String -> quoted; Integer (long/ulong) / Float (double, "R") -> invariant text; Bool -> true/false; Null -> null; NaN/Inf -> raw token (nan, +inf, -inf, inf).
   - `FormatString(string)`: quote; escape \\ and \" ; \n \r \t; other control, format (Cf, incl. bidi overrides) and U+2028/U+2029 as \uXXXX. Truncate source to 80 chars (never splitting a surrogate pair) and put the ellipsis OUTSIDE the closing quote ("abc..."…) so truncation is unambiguous.
2. Public API (additive, 0.2.1): `HumlDeserializeException(string message, string? key, int line, int column, Exception innerException)`; same message format as the 4-arg ctor. Baseline in PublicAPI.Unshipped.txt for net/ and netstandard2.1/. XML docs.
3. HumlDeserializer.CoerceScalar:
   - Replace the four catch blocks with one filtered catch (InvalidCast / Format / Overflow, ArgumentException only for Version) -> `Cannot convert {value} to '{underlying.Name}'.` + reason only where it adds info (overflow: out of range; Version: expected major.minor[.build[.revision]]). Pass ex as InnerException. Drop ex.Message from the text (avoids the value appearing twice on .NET 8+).
   - Enum by name (:769), non-string enum (:779), numeric gate (:862), NaN/Inf (:907/:920): use formatter and underlying.Name.
   - DateTimeFormatError: format raw via formatter. DateOnly: TryParseExact + DateTimeFormatError(raw, "DateOnly", "yyyy-MM-dd").
   - Null-to-non-nullable messages unchanged (they already say null).
4. Tests (new CoercionErrorMessageTests + ErrorValueFormatterTests; HumlDeserializeExceptionTests for new ctor): Guid, Guid?, Uri, Version, DateOnly, int overflow, ulong overflow, NaN/Inf into int, bool into enum, enum bad name, numeric gate, AllowReadingFromString bad number (value once), >80 chars, multi-line, bidi char, InnerException preserved. Tighten StringBackedScalarTests to assert '{typeName}' with quotes.
5. Docs: error-handling.md (message includes value, truncation, InnerException, privacy note); CHANGELOG [Unreleased].
6. Fixture-gaps rule: no parse-behaviour change -> N/A (record in notes).
7. Full rebuild with zero warnings; dotnet test all TFMs.

Out of scope (flag to user, don't fix): Float -> integral targets go through Convert.ChangeType, which rounds silently (1.5 -> 2).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-10 implementation (branch feat/issue-63-coercion-error-values, uncommitted at time of writing).
- Plan followed as recorded. Catch blocks collapsed into one filtered `catch (Exception ex) when (...)`; ConversionHint adds text only for overflow and Version.
- Lone surrogates are also escaped (a HUML \uD800 escape can produce one); a well-formed pair is kept and never split at the 80-char cut.
- Truncation counts source characters, not escaped output (80 newlines render as 160 chars + quotes + ellipsis).
- NaN/Inf messages gained 'Only float and double accept nan/inf.'
- Null-to-non-nullable messages unchanged (they already say null). ThrowIfNullForNonNullable (converter path) untouched.
- Evidence: full `dotnet build --no-incremental` zero warnings (RS0016 satisfied by both Unshipped baselines); `dotnet test` 1497/1497 on net8.0/net9.0/net10.0. Red-before-green: with the src changes stashed, 19 of the new/tightened tests failed against the old messages (incl. the StringBackedScalarTests Guid? row).
- Fixture-gaps rule (DoD #6): no parse behaviour changed (deserialiser messages only) -> nothing to stage in fixtures/extensions/.
- docs/api/*.yml is generated and git-ignored; no regeneration needed.
- Out of scope, flagged to user: Float -> integral targets go through Convert.ChangeType, which rounds silently (1.5 -> 2) instead of erroring.

AC #8 / DoD #4 left unchecked: the API is baselined in both Unshipped files and noted in the CHANGELOG, but api-freeze.md requires the written justification in the commit message, and nothing is committed yet. Tick both when the commit lands. Status stays In Progress pending Richard's review of the public API addition.

2026-12-10: Richard approved the additive HumlDeserializeException(string, string?, int, int, Exception) constructor for 0.2.1. Freeze justification is in the commit message (docs/internals/api-freeze.md). Ships in the same PR as .github/workflows/issue-triage.yml (separate commit). Float -> integral silent rounding split out as TASK-041.

2026-12-17: retargeted from 0.2.1 to 0.2.0. PR #65 was merged to main before stable was tagged, and Richard chose to ship it in 0.2.0 (see TASK-004).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Coercion errors now name the value that failed to convert (issue #63), e.g. `[line 2, col 4] Key 'Id': Cannot convert \"1111-not-a-guid\" to 'Guid'.`

What changed:
- New internal `ErrorValueFormatter` renders scalars for messages: strings quoted, escaped (\\n, \\t, control, Unicode format/bidi and line-separator chars, lone surrogates as \\uXXXX) and cut at 80 source chars with `…` outside the quote; other scalars invariant. Reusable by TASK-039's converter read context.
- `HumlDeserializer.CoerceScalar`: the four catch blocks become one; messages use the formatter and `underlying.Name` (fixes `'Nullable`1'` for T? targets); BCL `ex.Message` dropped (it repeated the value on .NET 8+) and kept as InnerException; hints only for overflow and Version. Enum, numeric-gate, NaN/Inf and date/time messages use the formatter too. DateOnly now reports its accepted form via DateTimeFormatError.
- Additive public API: `HumlDeserializeException(string, string?, int, int, Exception)`, baselined in both PublicAPI.Unshipped.txt files.
- Tests: CoercionErrorMessageTests (Guid, Guid?, Uri, Version x2, bool->Guid, overflow x2, nan/inf, numeric gate, value-once on AllowReadingFromString, enum x2, DateOnly, >80 chars, multi-line, date/time truncation, root scalar), ErrorValueFormatterTests, two ctor tests; StringBackedScalarTests now asserts the quoted type name and the value.
- Docs: error-handling.md (format, truncation, InnerException, privacy note), date-time.md; CHANGELOG [Unreleased].

Verification: zero-warning full rebuild; 1497/1497 tests on net8.0/9.0/10.0; 19 new assertions fail against the pre-change code.

Risks/follow-ups: values (possibly secrets) now appear in messages (documented); anyone matching the old message text breaks (rc-era, documented). Silent rounding of float -> integral targets is tracked separately as TASK-041.
<!-- SECTION:FINAL_SUMMARY:END -->
