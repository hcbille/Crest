# Crest repository instructions

These instructions apply to every coding agent working in this repository.
They hold on any machine and contain nothing private.

## Load the contribution skill first

Before changing source, tests, documentation or pull request text, load the
`crest-contribution` skill at `.agents/skills/crest-contribution/SKILL.md`
(Claude Code finds the same skill through `.claude/skills/crest-contribution`).
It carries the C# and Swift style, the architecture, UI and test rules, and
the pull request requirements. Every AI-assisted pull request must follow it,
and the pull request template asks the author to confirm that it did.

`CONTRIBUTING.md` and `Documentation/RepositoryGuardrails.md` remain the base
contract for setup, validation and change discipline.

Someone who isn't a vetted contributor can have only one pull request open
at a time (see "Who can contribute code" in `CONTRIBUTING.md`). Keep their
work in that one pull request.

## Addresses leaving Crest

Every address Crest hands to another app (copying, sharing, Markdown,
dragging) goes through Super Copy: Swift passes a `BrowserCopiedLink` that
only the core's `LinkToCopy` makes, and new trackers are `$removeparam` rules
in the core, never Swift code. The contribution skill's Architecture section
has the details.

## Versions come from git

- Pull requests never change the version. `Config/Version.xcconfig` holds the
  release line's anchor version and changes only when a maintainer opens a
  new line with `mise run version set --release X.Y.Z`.
- Every commit on `main` takes its version from git: the anchor plus the
  commits on main's first-parent history since it, as
  `.config/mise/lib/crest_version.py` computes. Pull requests therefore merge in any
  order without re-bumping.
- Do not change `CURRENT_PROJECT_VERSION`; the release pipeline owns
  distributed build numbers.

## Explicit release notes

- A pull request that changes app code adds one new fragment,
  `Documentation/ReleaseNotes/changes/<slug>.json`, holding its entries as
  `{"entries": [...]}`. The entries belong to the version of the commit that
  merges the pull request; one with several fixes lists one entry for each.
  Add `"platforms"` listing `mac`, `ios`, `windows` or `linux` when a change
  reaches only those platforms. An entry without `platforms` reaches every
  platform, the desktop shell for Windows and Linux included, so a change only
  the Apple apps receive lists `["mac", "ios"]`.
- Use a unique lowercase kebab-case ID and one of `new`, `improved`, `fixed`,
  or `internal`. Use `internal` only when the change should not appear in
  public release notes.
- Write public entry messages as concise user-facing outcomes rather than
  commit subjects, implementation details, issue IDs, or test descriptions.
- When a change includes a community contribution, from a pull request's
  author or co-author, end its public entry, and its line in the release
  write-up, with `Thanks to <Name> (@<GitHub login>).`
- Never reuse, change, move, or delete an existing entry, whether it is in a
  fragment or in the per-version files under
  `Documentation/ReleaseNotes/<major>.<minor>/`, which are history. The
  **Version and release notes** check enforces these rules on every pull
  request; after committing, run it locally with `mise run notes:check`.

## Generated localization catalog

- Whenever `CrestShared/Resources/Localizable.xcstrings` changes, treat the
  regenerated catalog as task-owned output and include it with the current
  work instead of leaving it as unrelated worktree noise.

## Published Chromium engine

- The release workflows cannot build Chromium; each downloads a prebuilt
  engine for its host, named by the key `.config/mise/lib/chromium_engine.py`
  computes over that host's inputs. Every host shares
  `CrestEngines/Chromium/source.lock.json`, `host-inputs.json`, `Patches/`,
  `Overlay/`, the engine contract headers, and the `engine:prepare`, `engine:apply`,
  `engine:configure` and `engine:build` tasks with the `chromium_host.py` they import. Each host adds its own: the
  Mac's `Apple/CrestChromiumHost.h`, and Windows' `Hosts/win-x64.json` with the
  layers it names under `Layers/` (`Desktop`, the desktop shell, and
  `Windows`).
- Keep code where only the hosts that compile it read it. Desktop shell
  sources and patches go in `Layers/Desktop`, Windows-only ones in
  `Layers/Windows`, never in the shared `Overlay/` or `Patches/`, so a desktop
  change needs only the Windows engine and the Mac's stays valid. A change to
  a shared input needs every host's engine.
- Any change to a host's inputs needs that host's engine published by a
  maintainer, as described under "Releasing" in
  `CrestEngines/Chromium/README.md`. A branch whose key has no published
  engine fails that host's next release. State in the pull request which
  hosts' engine inputs the change touches so the publishes are planned with
  the merge.
- Swift, native core, and packaging changes reuse the published engine and
  need no new one.
- The core links a prebuilt content filter by key:
  `CrestCore/native/ContentFilter/artifact.lock.json` names it. A change to
  that crate or its build recipe runs `mise run filter lock` and commits the
  lock; the `Content filter` workflow builds and publishes the new
  `content-filter-<key>` release in the merge queue, as its README describes.
  Say in the pull request that the content filter changed.

## Test retention and cleanup

- Never create, commit, or upload task-specific validation or results
  Markdown, security findings or audit reports, benchmark logs, screenshots,
  or closeout packets in this repository, including `Documentation/`. Put
  concise evidence in the pull request; keep necessary local artifacts outside
  the checkout.
- Documentation is for maintained product behavior and contributor
  instructions, not dated test totals, machine paths, investigation
  transcripts, or cleanup narratives. `Documentation/ReleaseNotes` and the
  generated roadmap remain supported public records.
- Keep the permanent suite focused on important, durable contracts: shared
  browsing and state behavior, persistence and migration, privacy and
  authorization boundaries, extension compatibility and recovery, and measured
  performance limits.
- Visual appearance, layout, animation, styling, and static UI copy are
  covered by manual product review. Do not add or retain permanent tests
  solely for those details. Retain UI-driven tests when their assertions
  protect browsing state, Space or window ownership, privacy, native input
  routing, accessibility semantics, or another durable behavioral contract.
- Temporary tests, probes, fixtures, and diagnostic harnesses may be used
  while reproducing an issue, developing a fix, or validating an experiment.
  Before handing off completed work, remove those temporary artifacts and any
  obsolete or redundant tests made unnecessary by the final implementation.
- Retain a regression test from a bug fix only when it protects an important
  behavior that is not adequately covered elsewhere. Its origin in a bug fix,
  age, or filename alone is not a reason to keep or delete it.
- Prefer one focused behavioral test at the owning layer over duplicated
  platform cases, source-text assertions, file-layout checks, trivial wrapper
  tests, or tests that mirror implementation details. Preserve separate
  platform coverage when adapters have distinct behavior.
- Before removing a permanent test, identify the contract it covered and the
  stronger retained coverage, or explain why that contract is obsolete. Do not
  delete a failing test merely to obtain a green run; resolve whether the
  product contract or the expectation changed.
- During cleanup, consolidate overlapping fixtures and cases rather than
  adding a new test framework. Run the affected retained tests and report what
  was removed, what protection remains, and any remaining validation gaps.

## Agent skills

> Fork-only: this section, `docs/agents/`, `.claude/agents/`, and the
> `.scratch/` and `.claude/agents/` ignore rules belong to `hcbille/Crest` and
> must never be pushed to `crest-browser/Crest`.
> Base upstream feature branches on `origin/main`, not on the fork's `main`.
> In this checkout they are untracked and ignored, and local `main` tracks
> `origin/main`; see `docs/agents/preferences.md`.
> Never commit HC's own harness files to upstream: this `AGENTS.md` section,
> `CONTEXT.md`, `docs/agents/`, `.claude/agents/`, `.claude/settings*`,
> `.scratch/`, memory files, and any other agent or tooling configuration HC
> added for her own workflow. They live only on the fork.

### Orchestration

The session HC talks to is always the orchestrator, running on Opus 5.5 (the
Driver in HC's `work.md`). It plans, decides, integrates and reports, and it
spins up subagents for the coding, testing, building and code review instead
of doing that work itself.

- Use the Crest agents defined in `.claude/agents/` (`crest-investigator`,
  `crest-implementer`, `crest-reviewer`, `crest-engine-builder`,
  `crest-packager`, `crest-ios-packager`, `crest-shipper`). Do not fall back
  to a general-purpose agent for work one of them covers.
  `crest-investigator`, `crest-implementer` and `crest-reviewer` run on
  Opus 5.5; the rest run on Sonnet.
- When no defined agent fits the work, or one is not available, stop and
  report back to HC with a proposal for a new agent type (name, purpose,
  tools). Do not improvise a replacement.
- When HC starts by describing a new feature or bug, run
  `/grill-me` before planning, so that both sides agree on
  what everything means. Ask every round's questions and wait for the answers.
- Save every decision to `.scratch/<feature-slug>/spec.md` (the behavior, the
  verified facts, the plan, the tooling and the process) as the grilling
  settles it, and keep it current as the plan changes. A new session must be
  able to read that file alone, get the full picture, and start without
  re-asking. When handing work to a new session, point it at that file.
- Never edit code before every answer is in. Always plan first, present the
  plan, and start development only after HC confirms it.
- Keep `CONTEXT.md` current. When grilling, an investigation or the work
  settles, changes or finds a domain term (a concept's meaning, scope or
  behavior), update the glossary in the same session and fix any entry the
  work has made untrue, so it never contradicts the code. It is untracked in
  this checkout; never commit it on an upstream feature branch.
- Keep a feature's build output for reuse until the feature is finished. Each
  feature gets one DerivedData folder in the scratchpad
  (`dd-<feature-slug>`), and every build, test and packaging step of that
  feature passes the same `-derivedDataPath`, so later builds are incremental.
  Never tell a subagent to delete build output after a step; name the folder
  in its prompt and say to keep it.
- When a feature is finished, clean up the session scratchpad (the
  `/private/tmp/claude-*/…/scratchpad` directory) before reporting back. Delete
  the build output in it (the `dd*` DerivedData folders run to several GB each)
  and the logs, scripts and probes. Keep anything HC still needs to review,
  and name it in the report.

### Review

Gemini 4 Neon is the reviewer, and `crest-reviewer` verifies what it finds.
Review before every commit and again before every pull request; the pull
request review covers the final branch diff and the drafted body.

1. The orchestrator starts Neon itself with T3 `delegate_task`: provider
   `antigravity`, model `gemini-4-neon`, `thought_level: high`,
   `role: review`, and `runtimeMode` left unset. Begin the task text with
   "Read-only review: don't edit files, commit, push, or run commands that
   change anything." Give it the full diff, the agreed design from
   `.scratch/<feature-slug>/spec.md`, and the worktree path, but not the
   orchestrator's own conclusions. Ask for findings with file, line, defect
   and the failure it causes.
2. Hand Neon's findings, the design and the worktree path to
   `crest-reviewer`, which returns a verdict for each finding: confirmed,
   refuted or unclear, plus any rule breach Neon missed.
3. Send confirmed findings to `crest-implementer` to fix, record each
   refuted finding with its evidence, and settle unclear ones before
   committing. If the fixes change the diff, review again from step 1.
4. Report every finding and what happened to it to HC, and put the summary in
   the pull request.

Every review is a new `delegate_task`, never a message to an earlier Neon
thread.

### Working preferences

Branching, builds, hand verification and wording rules for this fork, which
apply to every task. Read `docs/agents/preferences.md` before starting work.

.NET is installed at `~/.dotnet` and is not on `PATH`; run it as
`~/.dotnet/dotnet` (or `DOTNET_ROOT=~/.dotnet`) for CrestCore, the contract
generator and the core tests. Never install another SDK.

Every local test build of Crest gets a bundle ID of its own, so it runs next
to the installed Crest (`com.pauldavis.crest`) and next to other test builds.
Package the review copy described in `docs/agents/preferences.md`, never the
product identity.

### Issue tracker

Issues and specs live as local markdown files under `.scratch/<feature>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five-role vocabulary (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`), recorded as a `Status:` line. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: root `CONTEXT.md` plus `docs/adr/`, alongside `Documentation/Architecture/`. See `docs/agents/domain.md`.
