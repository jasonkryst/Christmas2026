# CI/CD, branch protection and releases

For the Holiday Party Night repository ([jasonkryst/HolidayPartyNight](https://github.com/jasonkryst/HolidayPartyNight), renamed from Christmas2026 in December 2026; GitHub redirects the old URLs). The container image keeps its original name, `ghcr.io/jasonkryst/christmas2026`.

Matches the setup in BookWheel and MyFinances.

## Branch protection: the "Protect main" ruleset

The repository ruleset (Settings → Rules → Rulesets) applies to the default branch:

- **No deleting `main` and no force pushes.**
- **Changes arrive by pull request only.** Squash merge only; stale approvals are dismissed on push. No approving review is required, because this is a solo project, the same as MyFinances.
- **Required status checks, and the branch must be up to date with `main`:**
  - `PR title`
  - `actionlint`
  - `secret-scan`
  - `Server (build + tests)`
  - `Client (typecheck + lint + build)`
  - `Docker image`
  - `Analyze (csharp)`
  - `Analyze (javascript-typescript)`
  - `dependency-review`
- **Code scanning gate:** CodeQL and Trivy results must have no errors and no high-or-higher security alerts.
- **Copilot code review** on each push to a PR.
- **Bypass:** repository admins, through a pull request only. That's for emergencies; nobody can push straight to `main`.

The ruleset is stored as code in [`.github/rulesets/protect-main.json`](../.github/rulesets/protect-main.json). To re-apply it after editing:

```bash
gh api -X PUT repos/jasonkryst/HolidayPartyNight/rulesets/<id> --input .github/rulesets/protect-main.json
```

To create it from scratch, use `-X POST repos/jasonkryst/HolidayPartyNight/rulesets`.

## Workflows

| Workflow | When | What |
|---|---|---|
| `ci.yml` | PRs, pushes to main | Conventional PR title; actionlint; gitleaks (full history); server build, tests and vulnerable-NuGet check; client typecheck, lint, build and `npm audit`; Docker image build → **container smoke test** (starts against Postgres, checks `/api/health` reports the right version and the client is served) → **Trivy gate** (fixable CRITICAL/HIGH fail) → SARIF to the Security tab. On `main`, pushes the multi-arch image as `:main` and `:sha-<commit>`. |
| `codeql.yml` | PRs, main, weekly | CodeQL `security-extended` for C# and TypeScript |
| `dependency-review.yml` | PRs | Blocks new dependencies with high-severity advisories |
| `release.yml` | Pushes to main | release-please (see below), then publishes the release images |

Every job runs on every PR, with no path filters, so a required check is never left pending.

## Automatic versioning

Versions follow [SemVer](https://semver.org/), driven by **conventional commit titles**. A squash merge uses the PR title, and the `PR title` check enforces the format:

| Title | Effect |
|---|---|
| `feat: Cookie Jar Dare` | Minor release (1.0.0 → 1.1.0) |
| `fix(phone): toast covers buttons` | Patch release (1.1.0 → 1.1.1) |
| `perf: …` | Patch release |
| `feat!: …`, or `BREAKING CHANGE:` in the body | Major release |
| `docs:`, `chore:`, `ci:`, `test:`, `refactor:`, `build:`, `style:` | No release (hidden from the changelog) |

The flow:

1. A merge to `main` runs `release.yml`. release-please opens or updates a **release PR** (`chore(main): release X.Y.Z`). That PR bumps `Directory.Build.props`, `src/client/package.json` and its lock file, and writes `CHANGELOG.md`.
2. The workflow turns on **auto-merge** for the release PR, so it merges by itself once CI passes.
3. When it merges, release-please tags `vX.Y.Z` and creates the GitHub release. The `publish` job then builds the image, runs the Trivy gate, and pushes `ghcr.io/jasonkryst/christmas2026:X.Y.Z`, `:X.Y`, `:X` and **`:latest`**.

The running version shows at `/api/health` and at the bottom of the home page. CI builds report `X.Y.Z-ci.<run>+<sha>`.

**History:** v1.0.0 to v1.2.0 were released by hand on Christmas Day. release-please continues from v1.2.0 (`bootstrap-sha` in `release-please-config.json`).

**Republishing a release's images:** Actions → Release → Run workflow → tag `vX.Y.Z`.

**Secret needed:** `RELEASE_PLEASE_TOKEN`, a fine-grained PAT with *Contents* and *Pull requests* read/write on this repo. A PR opened with the default `GITHUB_TOKEN` gets no CI runs, so it could never pass the required checks.

## Image tags (for `APP_TAG` in `.env`)

| Tag | Moves when | Use it for |
|---|---|---|
| `latest` | A release is published | Production (the default) |
| `1`, `1.2` | A matching release is published | Production, staying within a major or minor version |
| `1.2.3` | Never (fixed) | Pinning and rollback |
| `main` | Every merge to main | Trying unreleased changes |
| `sha-<commit>` | Never (fixed) | Debugging one build |

To roll back, set `APP_TAG=1.2.2`, then run `docker compose up -d`.
