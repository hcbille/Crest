# Working preferences

How HC wants agents to work in this fork, on any machine. These rules add to
the rest of `AGENTS.md` and the `crest-contribution` skill.

## Branches and the fork

- Remotes: `fork` is `hcbille/Crest`, where branches are pushed; `origin` is
  `crest-browser/Crest`, which receives pull requests.
- In this checkout, local `main` tracks `origin/main` and stays identical to
  it. The fork-only files (`CLAUDE.local.md`, `CONTEXT.md`, `docs/agents/`,
  `.claude/agents/`, `.scratch/`) are untracked and ignored, through
  upstream's `.gitignore` and `.git/info/exclude`, so they survive branch
  switches and can't be staged by accident. Never commit them in this
  checkout. `fork/main` on `hcbille/Crest` holds their committed copy;
  update it only when HC asks.
- Start every new feature or fix on a fresh branch:
  `git switch -c <name> origin/main`. One pull request per branch. If the
  current branch belongs to other work or its PR is merged, branch first; if
  unrelated uncommitted changes are present, point them out before going on.
- Never commit HC's own harness files to upstream: the agent-skills section of
  `AGENTS.md`, `CONTEXT.md`, `docs/agents/`, `.claude/agents/`,
  `.claude/settings*`, `.scratch/`, and any other agent or tooling
  configuration added for HC's workflow. They live only on the fork. Stage
  files by name on feature branches, never with `git add -A`, so none slips in.
- Before opening a pull request to `origin`, check that
  `git log origin/main..HEAD` holds no fork-only commits and
  `git diff --stat origin/main..HEAD` touches none of those files.
- Notes on how HC builds locally (Chromium workspace, source upgrades) stay
  in the fork, as standalone files on a personal branch such as
  `hc/chromium-workspace-notes`, never in upstream docs like
  `ForkMaintenance.md` or in feature pull requests.

## Builds

- .NET lives in `~/.dotnet` and is not on `PATH`. Use `~/.dotnet/dotnet` for
  CrestCore builds and tests, `mise run lint:dotnet`, and the
  contract generator (`mise run generate`). Do
  not install another SDK.
- Prepare or build Chromium (`mise run engine:prepare`,
  `mise run engine:build`) only when HC expressly allows it in the
  current session. Otherwise do the read-only checks, say what a build would
  take (tree, preparation, disk), and ask. Earlier approval does not carry
  over.
- Start any build that may run over about an hour detached from the session,
  so a tool time limit cannot stop it:

  ```sh
  (PATH="/Users/Shared/CrestChromium/tools/bin:/opt/homebrew/bin:$PATH" \
    nohup caffeinate -i mise run engine:build \
    --source <src> --ninja /Users/Shared/CrestChromium/tools/bin/ninja \
    --jobs 5 --min-free-gib 10 > <log> 2>&1 < /dev/null &)
  ```

  Confirm its parent is PID 1, then give HC the log path, a progress check
  (`grep -E '^\[[0-9]+/' <log> | tail -1`) and the stop command. Use
  `--jobs 5` for Chromium. If a build is stopped by a limit, restart it
  detached right away; ninja resumes.

## Build output

- A feature keeps one DerivedData folder in the session scratchpad,
  `dd-<feature-slug>`, for its whole life. Every build, test and packaging
  step of that feature reuses it with the same `-derivedDataPath`.
- Never delete build output between steps. Clean it up once, when the
  feature is finished (unregister apps with `lsregister -u` first, as
  described under Verification).

## Verification

- HC verifies every change by hand. End implementation work with a numbered
  checklist: each step says what to do and the expected result, covering
  every behavior the change touches (normal and private windows, each
  affected engine). Wait for HC's results before committing or opening a
  pull request, and put those results in the pull request.
- Test builds use their own bundle ID (the rule is in `AGENTS.md`). Package
  the review copy: build the `CrestChromiumUI` scheme (not
  `CrestChromiumUIProduct`) and package it with
  `mise run package:chromium-host` without `--product`. It
  becomes `com.pauldavis.crest.control-plane.chromium` ("Crest Chromium
  Experiment"), runs isolated with its own store and `--user-data-dir`, and
  signs with HC's Apple Development identity (team `ZTS43AYHUD`). When engine inputs are unchanged, download the
  published engine with
  `gh release download $(mise run --quiet engine:key tag) -R crest-browser/Crest`.
  Launch it detached with
  `CREST_ISOLATED_SESSION=1 "<app>/Contents/MacOS/Chromium" --crest-control-plane --user-data-dir=<own dir>`.
  It lacks the production entitlements. The passkey entitlement
  (`com.apple.developer.web-browser.public-key-credential`) is managed by
  Apple and only Crest's production App ID under the maintainer's team
  `3U2R97HLXF` holds it, so system passkeys and the Apple Passwords helper
  can't be checked in any local build. Say so in the checklist, and list
  those checks for the maintainer's signed build or the next published
  release. Keep the copy and its DerivedData while the feature is still
  being reviewed or fixed, so rebuilds are incremental (see "Build output"
  below). When the feature is finished, quit the copy, unregister it with
  `lsregister -u` while
  it is still on disk (the command does nothing for a missing path), and only
  then delete it. This covers every build output: DerivedData, scratchpad
  `dd*` folders, review folders and engine downloads. Confirm with
  `lsregister -dump | grep <path>` that no entry is left.

## Writing

- HC calls the link-preview overlay "Glance"; the code and product call it
  Peek (`BrowserPeek*`). Read "Glance" as Peek, not as a Quick Window, and
  write "Peek" in commits, branch names and pull request text.
- New UI reuses the design system in `CrestMac/DesignSystem`,
  `CrestMobile/DesignSystem` and `CrestShared/DesignSystem`. When a token or
  component is missing, extend the design system rather than styling inline.
- A release-note entry for HC's own pull request credits her as other
  contributors are credited: its `message` ends with
  `Thanks to HC Bille (@hcbille).` "HC Bille" is her GitHub display name,
  and credits use the contributor's display name and login. Don't shorten
  it to "HC", which only one older entry (0.11.67) uses.
- Edit existing repository JSON as text
  (the Edit tool, or an insertion before the closing braces) so every other
  line stays byte-identical, then check `git diff --stat` shows only the
  added lines. Re-serializing it with a JSON library rewrites escapes in
  unrelated entries.
