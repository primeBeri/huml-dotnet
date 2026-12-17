---
id: TASK-042
title: Add .NET 11 target framework support
status: To Do
assignee: []
created_date: '2026-12-17T11:19:48Z'
labels:
  - 0.2.1
  - build
milestone: m-1
dependencies: []
references:
  - https://github.com/primeBeri/huml-dotnet-examples
documentation:
  - docs/versioning.md
  - docs/internals/api-freeze.md
priority: medium
type: enhancement
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Huml.Net currently targets `netstandard2.1;net8.0;net9.0;net10.0`, and the tests run on net8.0, net9.0 and net10.0. Adding `net11.0` lets .NET 11 consumers get a TFM-specific build, and puts the library through .NET 11's analysers and runtime in CI. It is additive with no API change, which suits 0.2.1 (docs/versioning.md allows non-breaking additions in a patch).

Settle first: whether .NET 11 is out of preview yet. A preview-only SDK means holding the task or gating it behind a preview flag. Record the decision in this task.

Merge timing: releases are tagged from main, and stable 0.2.0 was not yet tagged when this task was created (2026-12-17, after 0.2.0-rc.3). Do not merge this before v0.2.0 is tagged, or it ships in 0.2.0 instead of 0.2.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Huml.Net and Huml.Net.SourceGeneration (where applicable) build for net11.0 with zero warnings under TreatWarningsAsErrors
- [ ] #2 Tests run green on net11.0 alongside net8.0, net9.0 and net10.0
- [ ] #3 The PublicAPI baselines cover the new TFM: confirm net11.0 can share the net/ folder used by net8.0/net9.0/net10.0, or add a folder
- [ ] #4 CI (ci.yml, publish.yml) installs the .NET 11 SDK, and global.json still resolves correctly
- [ ] #5 The packed nupkg contains a lib/net11.0 folder
- [ ] #6 CLAUDE.md, the README and docs that list supported frameworks are updated, and CHANGELOG [Unreleased] has an entry
- [ ] #7 The examples repo runs against .NET 11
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
