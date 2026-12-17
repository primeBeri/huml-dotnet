---
id: TASK-004
title: Run the beta feedback window and ship 0.2.0 stable
status: Done
assignee: []
created_date: '2026-06-12T23:28:00Z'
updated_date: '2026-12-17T13:33:35Z'
labels:
  - release
milestone: m-0
dependencies:
  - TASK-001
  - TASK-002
  - TASK-003
documentation:
  - docs/versioning.md
  - docs/plans/2026-06-10-beta-release-goals.md
priority: medium
ordinal: 4000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
0.2.0-beta.1 shipped to NuGet.org on 2026-06-13. Per docs/versioning.md, beta means feature-complete and stabilising — only bug fixes accepted on this line. Define a feedback window (suggest 4-6 weeks), monitor NuGet download stats and GitHub issues, fix reported bugs as beta.2+ patches if needed, then promote to stable 0.2.0. The release mechanics mirror the beta: roll CHANGELOG [Unreleased] to [0.2.0] with a fresh [Unreleased] inserted, tag v0.2.0 (publish.yml publishes via OIDC on tag push), create the GitHub Release (not pre-release), verify NuGet indexing, and run the examples repo CI against the published 0.2.0. Update the README beta caveat when stable lands.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A feedback-window end date is agreed with Richard and recorded on this task
- [x] #2 All bugs reported during the window are fixed or explicitly deferred with rationale
- [x] #3 CHANGELOG rolled, v0.2.0 tagged, both packages live on NuGet.org, GitHub Release created (non-prerelease)
- [x] #4 Examples repo CI green against the published 0.2.0
- [x] #5 README and docs site no longer describe the package as beta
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

## Comments

<!-- COMMENTS:BEGIN -->
author: comprehensive-review-2026-07-07
created: 2026-07-07 08:12

---

2026-07-07 comprehensive review note: 0.2.0-beta.2 shipped on 2026-07-01 (HumlConverterFactory + Nullable<T> auto-unwrap), so the beta soak now covers beta.2. Two routine dependabot PRs are open and should be merged before cutting stable: #31 (nuget-minor-patch group) and #28 (actions-all group). Additionally, TASK-019 (duplicate serialisation of overridden/shadowed properties — verified round-trip-breaking bug) has been raised into m-0 and should gate the stable release.

---

author: Claude
created: 2026-07-07 19:05

---

**0.2.0-rc.1 is staged and awaiting the tag decision** (2026-07-07, autonomous m-0 run).

Completed this run:
- **TASK-019 Done** (commit 0339281): overridden/`new`-shadowed properties now serialise exactly once, derived-most declaration wins; the source generator received the matching fix for shadowed properties (it silently read the base value); reflection vs source-gen parity is pinned by test. 13 new regression tests.
- **Dependabot PRs merged**: #28 (actions-all) and #31 (Meziantou.Analyzer 3.0.117, Test.Sdk 18.7.0) — both squash-merged with green checks, full suite re-verified locally afterwards. No blockages to record.
- **TASK-003 Done** (commit 6618bb8): PublicApiAnalyzers enforces the API freeze at build time against per-TFM baselines in src/Huml.Net/PublicAPI/; RS0016 failure demonstrated locally and in CI (run 28891269950 on a throwaway branch, since deleted); docs/public-api.txt retired.
- **RC readiness verified** (commit 4671d98): zero-warning full rebuild; 1342 tests green on net8.0/net9.0/net10.0; `dotnet pack -c Release` succeeds; CHANGELOG [Unreleased] rolled to [0.2.0-rc.1] - 2026-07-07 with fresh [Unreleased]; draft release notes in docs/plans/2026-07-07-0.2.0-rc.1-release-notes.md.

**Deliberately NOT done (needs explicit approval):** pushing the `v0.2.0-rc.1` tag (publish.yml auto-publishes to NuGet.org via OIDC on tag push), publishing any package, or creating a GitHub Release. The release-notes draft includes the exact mechanics for when the tag decision is made. TASK-005 and all m-1+ work were excluded per the 0.2.x bug-fix-only policy.

---

author: Claude
created: 2026-07-07 20:05

---

**0.2.0-rc.1 RELEASED** (2026-07-07, with Richard's explicit approval).

- Tag `v0.2.0-rc.1` pushed at main HEAD (0d30d00, CI green).
- Publish workflow run 28894954547 succeeded: **both** packages pushed to NuGet.org via OIDC — `Huml.Net.0.2.0-rc.1` and `Huml.Net.SourceGeneration.0.2.0-rc.1` (HTTP Created on both).
- GitHub pre-release live: https://github.com/primeBeri/huml-dotnet/releases/tag/v0.2.0-rc.1 (marked pre-release, notes from the docs/plans draft).
- Release-notes doc updated to RELEASED status (commit 02d55c3). NuGet indexing verification in progress; examples-repo CI against the published rc.1 remains outstanding (AC #4 applies to stable 0.2.0 but a soak run against rc.1 is recommended).

---

author: Claude
created: 2026-07-07 20:08

---

NuGet indexing verified: both `Huml.Net 0.2.0-rc.1` and `Huml.Net.SourceGeneration 0.2.0-rc.1` are now listed in the public flat-container index. Release mechanics for rc.1 are fully complete. Remaining before stable 0.2.0: RC soak over the feedback window, examples-repo CI against the published rc.1, then the non-prerelease v0.2.0 tag/release with README/docs beta-caveat removal.

---

author: Claude
created: 2026-12-10T11:28:05Z

---

**RadKit soak feedback (2026-12-10): GitHub #53–#59 triaged; fixes for #53–#58 implemented on local branch `fix/radkit-issues-53-58` (uncommitted, awaiting Richard's review).** All are internal changes with NO public API change (PublicApiAnalyzers green): TASK-034 (#53 empty root unreadable), TASK-035 (#54 nan/inf into object), TASK-036 (#55 ulong range — note: AST `HumlScalar.Value` can now be `ulong`, documented as a 'Changed' entry), TASK-037 (#56 lenient ISO 8601 reading), TASK-006 (#57 Guid/Uri/Version), TASK-038 (#58 collectible-ALC cache leak). #59 is a public-API design item, parked as TASK-039 pending approval and target release.

**Release-line decision needed:** docs/versioning.md says rc = critical fixes only. #53–#55 are round-trip failures of the library's own output (data written that cannot be read back) and #58 is a process-lifetime leak for plug-in hosts — I recommend cutting **0.2.0-rc.2** with all six and restarting the soak, rather than shipping 0.2.0 stable without them. #56/#57 are behaviour widenings (more input accepted, Guid/Uri/Version now scalars); if they are judged non-critical they could be held for 0.2.1, but they are on the same branch and would need splitting out.

**CI is currently red on main for an unrelated reason:** advisory GHSA-23fw-v26w-5fgq (published 2026-09-08) flags Microsoft.Build.Tasks.Git 10.0.300 (transitive via Microsoft.SourceLink.GitHub), and NU1902 is an error under TreatWarningsAsErrors — so every build fails, including all open dependabot PRs (e.g. #52 is red). The branch bumps SourceLink to the patched 10.0.303 (build-only, PrivateAssets=All, no consumer impact). Merge that first (or cherry-pick it to main) to unblock CI and the dependabot PRs.

---

author: Claude
created: 2026-12-10T11:39:18Z

---

**Decision 2026-12-10 (Richard): the RadKit fixes ship as 0.2.0-rc.2**, restarting the RC soak before stable 0.2.0. All six (TASK-034/035/036/037/006/038) go in, plus the SourceLink 10.0.303 bump and global.json moved to SDK 10.0.400 / rollForward latestFeature (C# Dev Kit needs >= 10.0.400). TASK-039 (#59) is targeted at 0.2.1, not rc.2. Branch `fix/radkit-issues-53-58` committed and pushed with a PR opened. Remaining after merge (needs approval at the time, as with rc.1): roll CHANGELOG [Unreleased] -> [0.2.0-rc.2], tag `v0.2.0-rc.2` (publish.yml auto-publishes on tag push), GitHub pre-release, NuGet indexing check, then close #53-#58.

---

author: Claude
created: 2026-12-10T11:50:57Z

---

**0.2.0-rc.2 RELEASED** (2026-12-10, with Richard's explicit approval).

- PR #60 (RadKit fixes #53–#58) merged by Richard as 2a918f7.
- Dependabot #52 fixed and squash-merged as 09bd2e0: main merged into the branch, the SourceLink conflict resolved to dependabot's 10.0.401 (newer, also patched), and the three new Meziantou 3.0.291 MA0054 errors fixed by embedding MissingMethodException as innerException (no API or message change). Note: #52 had been red since 2026-10-02 because of MA0054, not only the SourceLink advisory. Still open and out of scope for an rc: #42/#48/#50 (major bumps: xunit.runner.visualstudio 4, MinVer 8, xunit.v3 4) and #45 (actions-all).
- Release prep PR #61 squash-merged as 4361109: CHANGELOG rolled to [0.2.0-rc.2] - 2026-12-10 with a fresh [Unreleased] (and the missing beta.2/rc.1 compare links added), README banner on rc.2, release notes in docs/plans/2026-12-10-0.2.0-rc.2-release-notes.md.
- Lightweight tag `v0.2.0-rc.2` on 4361109 (matching rc.1). publish.yml run 48539245876 succeeded: both `Huml.Net.0.2.0-rc.2` and `Huml.Net.SourceGeneration.0.2.0-rc.2` pushed (HTTP Created).
- GitHub pre-release: https://github.com/primeBeri/huml-dotnet/releases/tag/v0.2.0-rc.2

Remaining before stable 0.2.0: NuGet indexing check (in progress), point the examples repo and RadKit at rc.2, agree the rc.2 soak end date (AC #1), then the non-prerelease v0.2.0.

---

author: Claude
created: 2026-12-10T11:58:16Z

---

NuGet indexing verified (about 7.5 minutes after the push): both `Huml.Net 0.2.0-rc.2` and `Huml.Net.SourceGeneration 0.2.0-rc.2` are listed in the public flat-container index. Issues #53–#58 were auto-closed by #60 and each now has a 'released in rc.2' comment with its upgrade notes; #59 stays open (TASK-039, 0.2.1). The rc.2 release mechanics are complete. Remaining before stable 0.2.0: point the examples repo and RadKit at rc.2, agree the soak end date (AC #1), then the non-prerelease v0.2.0.

---

created: 2026-12-17T09:53:47Z

---

**Decision 2026-12-17 (Richard): the rc.2 soak ends today; release 0.2.0 stable.** AC #1 is met by this decision. AC #2: the only report during the rc.2 window was #63, which was fixed in PR #65 (TASK-040, merged by Richard 2026-12-10). #59 is explicitly deferred to 0.2.1 (TASK-039, needs new public API). TASK-041 (float -> integral silent rounding) was found in review, not reported, and is deferred: fixing it rejects documents that load today, so its release target is undecided.

**Scope decision (Richard): include #65 in 0.2.0**, even though it was planned for 0.2.1 and was not in an RC. Reasons: message text plus one additive constructor, 21 new tests, CI green, and requested by RadKit. TASK-040 is retargeted to 0.2.0. Release prep is on branch `release/0.2.0`. It contains the CHANGELOG roll, the README stable banner, removal of the 'Beta limitation' wording in source-generator.md, the new ctor moved Unshipped -> Shipped in both PublicAPI baselines, and release notes in docs/plans/2026-12-17-0.2.0-release-notes.md. Verified locally: Release full rebuild has zero warnings; 1497/1497 tests on net8/9/10; `dotnet pack` at 0.2.0 produces both nupkgs.

---

created: 2026-12-17T10:27:53Z

---

**Paused 2026-12-17 at Richard's request, before any irreversible step.** State: PR #66 (release/0.2.0, commit e833209) is open with CI pending. Nothing is merged, tagged or published. All 13 examples passed locally against a 0.0.0-source pack of the release branch, and the throwaway packages were removed. To resume: check that #66 CI is green, merge, tag `v0.2.0` on the merge commit and push it (this publishes to NuGet). Then create a non-prerelease GitHub Release from docs/plans/2026-12-17-0.2.0-release-notes.md, verify NuGet indexing, bump the examples repo from rc.1 to 0.2.0 and check its CI, comment on #63, and close this task. Note: this repo's .git/config now sets user.email to the GitHub no-reply address, because GH007 blocked pushes with the private email.

---

created: 2026-12-17T11:08:27Z

---

**Decision 2026-12-17 (Richard): cut 0.2.0-rc.3 first**, so RadKit can check the two changes since rc.2 before stable. Stable 0.2.0 follows the RadKit check. #67 (TASK-041, float literals rejected for integer types, breaking) was squash-merged with Richard's approval as 721f7c1, so rc.3 = rc.2 + #65 + #67. Release prep is on branch `release/0.2.0-rc.3`: CHANGELOG [Unreleased] -> [0.2.0-rc.3], README banner on rc.3, the #65 ctor moved Unshipped -> Shipped (it ships in rc.3), and release notes with a RadKit checklist in docs/plans/2026-12-17-0.2.0-rc.3-release-notes.md. PR #66 (stable prep) is closed as superseded; its branch `release/0.2.0` is kept for reuse (README stable banner, source-generator wording, stable notes). Verified: Release rebuild has zero warnings; 1526/1526 on net8/9/10; packs at 0.2.0-rc.3.

---

created: 2026-12-17T11:31:28Z

---

**0.2.0-rc.3 RELEASED** (2026-12-17, requested by Richard for a RadKit check).

- PR #67 (TASK-041) squash-merged as 721f7c1 with Richard's approval; release prep PR #68 squash-merged as 127ae80 with CI green.
- Lightweight tag `v0.2.0-rc.3` on 127ae80, matching rc.1 and rc.2. publish.yml run 50039240722 succeeded: both `Huml.Net.0.2.0-rc.3` and `Huml.Net.SourceGeneration.0.2.0-rc.3` were pushed (HTTP Created).
- GitHub pre-release: https://github.com/primeBeri/huml-dotnet/releases/tag/v0.2.0-rc.3. The body is the release-notes doc with absolute links, minus the status and mechanics sections.
- NuGet indexing confirmed about 18.5 minutes after the push; both packages are in the flat-container index.

Remaining before stable 0.2.0: Richard's RadKit check on rc.3 (the checklist is in the rc.3 notes). Then a stable prep PR reusing branch `release/0.2.0` (README stable banner, source-generator wording, stable notes; refresh the notes to cover rc.3), tag `v0.2.0`, a non-prerelease GitHub Release, the NuGet indexing check, an examples-repo bump (still on rc.1) with green CI (AC #4), and a 'released' comment on #63.

---

created: 2026-12-17T12:51:37Z

---

**RadKit rc.3 result and stable decision (2026-12-17).** RadKit checked rc.3: no code changes were needed apart from the intended behaviour, and RadKit deleted its GuidConverter. It reported four issues: numbers shown as parsed rather than as written, converter exceptions not wrapped, inconsistent location formats, and AOT warnings pointing at a future API. Richard decided to fix all four and **go straight to stable with no rc.4**. They are fixed in PR #70 (TASK-043, merged as 4d95ff0, CI green). PR #69 (rc.3 bookkeeping) was merged as b14d921. Stable prep is on branch `release/0.2.0-stable`: the CHANGELOG [Unreleased] rolled to [0.2.0] - 2026-12-17; the README stable banner; 'Beta limitation' changed to 'Limitation' in source-generator.md; release notes in docs/plans/2026-12-17-0.2.0-release-notes.md, covering upgrades from rc.3 and from rc.2. PublicAPI Unshipped is already empty, because the only 0.2.0 addition shipped in rc.3.

---

created: 2026-12-17T13:33:35Z

---

**0.2.0 STABLE RELEASED** (2026-12-17, Richard's decision: straight to stable after the rc.3 RadKit check).

- PR #70 (TASK-043, the RadKit rc.3 fixes) squash-merged as 4d95ff0; release prep PR #71 squash-merged as c50f322, both with CI green.
- Lightweight tag `v0.2.0` on c50f322. publish.yml run 50057593066 succeeded: both `Huml.Net.0.2.0` and `Huml.Net.SourceGeneration.0.2.0` were pushed (HTTP Created).
- GitHub Release (latest, not pre-release, not draft): https://github.com/primeBeri/huml-dotnet/releases/tag/v0.2.0
- NuGet indexing confirmed about 40 minutes after the push, slower than rc.2/rc.3 (validation; no NuGet incident was open).
- Examples repo: all 13 examples pass locally against the published 0.2.0; huml-dotnet-examples#5 bumps the default to 0.2.0, CI `run-examples` is green, and it is squash-merged as 56533e6. The commit used the no-reply address via `git -c user.email`; that repo's config is unchanged.
- #63: a 'released in 0.2.0' comment was posted.
- README now says Stable; the 'Beta limitation' wording is removed from source-generator.md.

AC #3–#5 are met. DoD: for the release-prep PR, the zero-warning Release rebuild and 1561/1561 tests on net8/9/10 passed; the CHANGELOG was rolled; there is no public API change (Unshipped is empty); no parse-behaviour changes.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Huml.Net **0.2.0**, the first stable release, shipped on 2026-12-17 after a beta.1 → beta.2 → rc.1 → rc.2 → rc.3 soak, mostly driven by RadKit feedback (#53–#58, #63, and the rc.3 check). The final candidate (rc.3) was followed by four message and behaviour fixes (TASK-043, PR #70), and Richard chose not to cut an rc.4. Both packages are on NuGet.org, the GitHub Release is live (latest), and the examples repo targets 0.2.0 with CI green. Deferred to 0.2.1: #59 converter read context (TASK-039) and the .NET 11 target (TASK-042).
<!-- SECTION:FINAL_SUMMARY:END -->
