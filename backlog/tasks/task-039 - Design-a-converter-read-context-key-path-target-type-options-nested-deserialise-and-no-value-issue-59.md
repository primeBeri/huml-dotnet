---
id: TASK-039
title: >-
  Design a converter read context: key/path, target type, options, nested
  deserialise, and 'no value' (issue #59)
status: To Do
assignee: []
created_date: '2026-12-10T11:12:13Z'
updated_date: '2026-12-10T11:39:15Z'
labels:
  - converters
  - design
  - public-api
  - radkit
  - 0.2.1
milestone: m-1
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet/issues/59
  - https://github.com/primeBeri/huml-dotnet/issues/30
  - tests/Huml.Net.Tests/Serialization/ConverterReadWorkaroundTests.cs
documentation:
  - docs/internals/api-freeze.md
  - docs/versioning.md
priority: medium
type: feature
ordinal: 29000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Reported from RadKit on 0.2.0-rc.1. HumlConverter<T>.Read(HumlNode) receives only the value node. A converter cannot name the key in its errors, does not know the type being converted to (a factory-made converter serving T and T? needs it; STJ passes typeToConvert), cannot see the options (naming policy, delegating a nested value back to the serialiser), and cannot say 'no value': a converter for value-type T that also serves T? (Nullable auto-unwrap, TASK-018 / #30) can only return a real member, so a lenient enum converter turns an author's typo into an explicit default instead of 'unset, inherit from parent'. Any fix adds public API (a read-context type and a Read overload), which the API freeze and the rc 'critical fixes only' policy do not allow on the 0.2.0 line. It needs a written design approved by Richard, targeted at 0.2.1 or 0.3.0, before implementation. HumlWriterContext is the write-side precedent.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A written design in docs/plans/ covers the context shape (key, path, target type, options, nested Deserialize), the 'no value' semantics for nullable and non-nullable targets, compatibility with existing Read(HumlNode) converters, and source-generator parity
- [ ] #2 Richard has approved the design and the target release before implementation starts
- [ ] #3 Existing converters that override only Read(HumlNode) keep working unchanged
- [ ] #4 A converter can map an invalid value to null for a T? property while still serving T
- [ ] #5 Converter errors can name the key and line the way built-in errors do
- [ ] #6 Public API additions are baselined in PublicAPI.Unshipped.txt with a freeze justification
- [ ] #7 Docs (converters guide) and CHANGELOG are updated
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

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude
created: 2026-12-10T11:27:59Z

---

**Triage 2026-12-10 (issue #59) — blocked on design approval, not on the spec.** No HUML v0.2 drift is involved; the blocker is that every real fix adds public API, which the API freeze (docs/internals/api-freeze.md) and the rc 'critical fixes only' policy (docs/versioning.md) keep off the 0.2.0 line. Target: 0.2.1 (additive, allowed by versioning.md) or 0.3.0 — Richard to decide.

**What already works today (verified, pinned by tests/Huml.Net.Tests/Serialization/ConverterReadWorkaroundTests.cs):**
1. 'No value' for a T? property: register a converter for `T?` itself (`HumlConverter<Highlight?>`) alongside the `T` one. A direct CanConvert match wins over the Nullable<T> auto-unwrap (ConverterCache.TryResolveDirect runs before the unwrap), so its Read can return null -> property left null/'unset'.
2. Target type + options: create converters through a `HumlConverterFactory`; `CreateConverter(Type typeToConvert, HumlOptions options)` receives both, and the factory can capture them in the converter instance.

**What genuinely needs new API:** the key/path for converter errors, nested `Deserialize<T>(node)` delegation from inside Read, and a single converter serving both T and T? that can say 'no value'.

---

author: Claude
created: 2026-12-10T11:27:59Z

---

**Proposed shape (for review, not yet approved):**
```csharp
public sealed class HumlReadContext {
  public string? Key { get; }            // enclosing mapping key, null at root / in sequences
  public string Path { get; }            // lazily built, e.g. "badges.items[2]" — only materialised when read
  public Type TypeToConvert { get; }     // may be Nullable<T> when serving T?
  public HumlOptions Options { get; }
  public T? Deserialize<T>(HumlNode node);          // re-enter the pipeline for nested values
  public HumlDeserializeException Error(string message, HumlNode node); // pre-filled key/line/col
  public void SkipValue();               // 'no value': property keeps its initialiser; dict entry / list element omitted
}
public abstract class HumlConverter<T> {
  public abstract T? Read(HumlNode node);                                   // unchanged (compat)
  public virtual T? Read(HumlReadContext context, HumlNode node) => Read(node); // new, called by the pipeline
}
```
Open questions for Richard: (a) 0.2.1 vs 0.3.0; (b) SkipValue semantics inside sequences (omit element vs null) and for constructor-bound parameters (use default / throw?); (c) Path cost — a linked frame struct on the deserialiser stack keeps it allocation-free until requested; (d) whether to eventually make the old Read(HumlNode) virtual (non-breaking for implementers, but RS0016/RS0017 churn) so new converters need only the context overload; (e) source-generator parity — the generated resolver path already funnels through DeserializeNode, so the context is threaded in one place. Next step once approved: write docs/plans/<date>-converter-read-context.md (AC #1) and take the task into progress.

---

author: Claude
created: 2026-12-10T11:39:15Z

---

**Decision 2026-12-10 (Richard): target release is 0.2.1** — additive public API on the 0.2.x line, as docs/versioning.md allows after stable. Open question (a) is resolved; (b)–(e) remain for the design doc. AC #2 stays unchecked until the written design itself (AC #1) is approved. Not part of 0.2.0-rc.2.

---
<!-- COMMENTS:END -->
