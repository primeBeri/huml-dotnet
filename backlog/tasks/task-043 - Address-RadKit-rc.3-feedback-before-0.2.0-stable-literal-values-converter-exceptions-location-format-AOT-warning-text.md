---
id: TASK-043
title: >-
  Address RadKit rc.3 feedback before 0.2.0 stable (literal values, converter
  exceptions, location format, AOT warning text)
status: Done
assignee: []
created_date: '2026-12-17T12:42:11Z'
updated_date: '2026-12-17T12:51:34Z'
labels:
  - 0.2.0
  - bug
milestone: m-0
dependencies: []
documentation:
  - docs/error-handling.md
  - docs/number-handling.md
  - docs/aot-trimming.md
modified_files:
  - src/Huml.Net/Parser/HumlNode.cs
  - src/Huml.Net/Parser/HumlParser.cs
  - src/Huml.Net/Serialization/ErrorValueFormatter.cs
  - src/Huml.Net/Serialization/HumlDeserializer.cs
  - src/Huml.Net/Serialization/ConverterCache.cs
  - src/Huml.Net/Exceptions/HumlParseException.cs
  - src/Huml.Net/HumlSerializer.cs
  - tests/Huml.Net.Tests/Serialization/ConverterExceptionTests.cs
  - tests/Huml.Net.Tests/Serialization/ErrorValueFormatterTests.cs
  - tests/Huml.Net.Tests/Serialization/FloatIntoIntegerTests.cs
  - tests/Huml.Net.Tests/Exceptions/HumlParseExceptionTests.cs
  - tests/Huml.Net.Tests/Lexer/LexerAllocationTests.cs
  - tests/Huml.Net.Tests/AotWarningTextTests.cs
  - docs/error-handling.md
  - docs/number-handling.md
  - docs/custom-converters.md
  - docs/aot-trimming.md
  - CHANGELOG.md
priority: high
type: bug
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RadKit tested 0.2.0-rc.3 (2026-12-17) and reported four issues to fix before stable.

1. Conversion errors print the parsed number, not the literal as written. So `min-revit-version: 2025.0` reports "Cannot convert 2025 to 'Int32'. Integer types need an integer literal, without a decimal point…", which hides the decimal point the error is about (TASK-041). `1e3` shows 1000, and `0x1FF` shows 511.
2. An exception thrown by a custom converter's Read reaches the caller unwrapped: not a HumlDeserializeException, with no key, line or column. Constructor and setter exceptions, and built-in conversions, are already wrapped.
3. Parse errors say `[2:8]` while deserialise errors say `[line 2, col 8]`.
4. The RequiresUnreferencedCode/RequiresDynamicCode messages point at "a future HumlTypeInfo overload", an API that doesn't exist.

Decisions (Richard, 2026-12-17):
- (1) print the literal as written;
- (2) wrap converter exceptions with key/line/column, keeping the original as InnerException;
- (3) use `[line N, col M]` for both exception types;
- go straight to stable, with no rc.4.

All four change only message text, apart from (2), which changes the exception type callers see. That is acceptable only before stable.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Conversion error messages show numeric scalars exactly as written in the document (2025.0, 1e3, 0x1FF, 1_000), via internal source text on the AST that does not change HumlNode equality, hashing, ToString or the public API
- [x] #2 A float without source text (a hand-built HumlScalar) still renders as a float, e.g. 2025.0 rather than 2025
- [x] #3 An exception from a custom converter's Read (property-level, type-level or options-registered, including through the Nullable<T> adapter) surfaces as HumlDeserializeException naming the converter and the original exception type and message, with key, line and column and the original as InnerException
- [x] #4 A HumlDeserializeException a converter throws with a position passes through unchanged; one without a position gets the key and position added; OperationCanceledException and OutOfMemoryException pass through unwrapped
- [x] #5 HumlParseException.Message uses the format [line N, col M] message
- [x] #6 The trimming/AOT warning messages no longer promise a future API, and name the source generator as the supported AOT path
- [x] #7 Regression tests cover each point and fail against the rc.3 code
- [x] #8 CHANGELOG [Unreleased] and docs (error-handling, number-handling, aot-trimming) are updated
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
1. Numbers as written: add `internal string? SourceText { get; init; }` to HumlNode (the base equality override excludes body members, so equality, hashing, ToString and the public API are unchanged). The parser sets it from the token text on Int/Float scalars, and ErrorValueFormatter prefers it. A float with no source text gets `.0` appended when it is whole.
2. Converter wrapping: a single `ReadWithConverter` helper in HumlDeserializer, used at all three converter call sites (property-level, cache lookup for a property, type-level in DeserializeNode). It wraps every exception except a positioned HumlDeserializeException, OperationCanceledException and OutOfMemoryException. The user's converter is named, unwrapped from NullableConverterAdapter and without the generic arity suffix.
3. HumlParseException message becomes `[line N, col M] msg`.
4. Rewrite the RequiresUnreferencedCode/RequiresDynamicCode text.
5. Tests for each point, checked to fail against rc.3; docs; CHANGELOG; examples run.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implementation notes (2026-12-17):
- LexerAllocationTests.Deserialize_span_path_does_not_allocate_input_string: span-path allocation measured at 1152 B on main and 1200 B with the change, the same on net8/9/10 (+8 B for each of the six AST nodes). The fixed budget was raised by exactly 48 (1024 -> 1072), keeping the original 12 B margin, so an input copy (~90 B more) still fails it. Reasons are recorded in the test comment.
- FloatIntoIntegerTests asserted the old parsed-value text (8080.0 shown as 8080, 1e20 as 1E+20); updated to the literal as written, with 2025.0 and 1_000.0 added.
- Known limit: converters reached through a keyless path (list elements, dictionary values, and the source-generated resolver path, which calls DeserializeNode) are wrapped with Key = null, so the message has no location prefix, but Line/Column are set. This matches the other keyless errors (the existing ctor contract: key null means the message is emitted as-is). Threading keys through DeserializeNode was judged out of scope for a pre-stable fix.
- Real-output probe (throwaway console app against the source): `port: 8080.0` -> `[line 1, col 6] Key 'port': Cannot convert 8080.0 to 'Int32'. ...`; `1e3` -> `Cannot convert 1e3`; the parse error -> `[line 2, col 4] Expected ']'...`; the converter example in custom-converters.md matches its real output exactly.

Verification:
- `dotnet build -c Release --no-incremental`: zero warnings.
- `dotnet test -c Release`: 1561/1561 on net8.0, net9.0 and net10.0 (1526 before; +35).
- Against rc.3 source (only the SourceText property kept so the tests compile): 36 of the new or changed tests fail. The ones that pass are the unchanged-behaviour checks (pass-through, cancellation, equality, 1.5/1e300 rendering).
- Examples repo: all 13 pass against a 0.0.0-source pack, which was then removed along with its cache entries.
- No public API change (PublicApiAnalyzers green; SourceText is internal). No new parse error-or-not behaviour, so no fixture gap.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed the four issues RadKit found in 0.2.0-rc.3. Merged as PR #70 (4d95ff0), with CI green.

- Error messages quote numbers as written: `8080.0`, not `8080`. This uses an internal `HumlNode.SourceText`, which is excluded from equality.
- An exception from a converter's `Read` becomes a positioned `HumlDeserializeException`, with the original as `InnerException`. Positioned `HumlDeserializeException`s, cancellation and out-of-memory pass through.
- `HumlParseException` uses `[line N, col M]`.
- The AOT warning text no longer promises a future API.

There is no public API change. Tests: 1561/1561 on net8/9/10; 36 of the new assertions fail against rc.3; all 13 examples pass. It ships in 0.2.0 stable (Richard's decision: no rc.4).
<!-- SECTION:FINAL_SUMMARY:END -->
