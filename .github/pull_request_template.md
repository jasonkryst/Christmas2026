## What and why

<!-- What does this change, and why? -->

## How I tested it

<!-- Commands run, what you checked by hand (phone sizes, TV sizes), screenshots for UI changes. -->

## Checklist

- [ ] **PR title is a conventional commit** (`feat: …`, `fix(phone): …`, `docs: …`). It becomes the squash commit and the release notes, and `feat`/`fix`/`perf` cut a release automatically. Add `!` for a breaking change.
- [ ] The version is untouched (release-please bumps it)
- [ ] Tests added or updated (`dotnet test`), client typecheck and lint clean
- [ ] Phone checked at 320×568, TV at 1280×610 and 3840×2160 for UI changes
- [ ] Nothing secret in code, tests or screenshots; no names or room codes sent to analytics
- [ ] Docs updated (README, docs/) where behaviour changed
