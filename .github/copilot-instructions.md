# Copilot instructions for aedt-launcher

## Code comments

- Write code comments in **English**.
- Add comments only where clarification is needed. Do not write comments that restate the code.

## Commit messages

- Write commit messages in **English**.
- Use a short summary on the first line, followed by a body explaining the reason for the change when needed.

## Versioning and releases

- Use semantic version tags in the form `vMAJOR.MINOR.PATCH` (e.g. `v0.1.2`).
- Keep the tag in sync with `<Version>` in `aedt-launcher/aedt-launcher.csproj` (e.g. `0.1.2`).
- Create a release tag only on a commit that includes the matching `<Version>` change.
- Pushing a `v*` tag runs `.github/workflows/release.yml`, which builds the win-x64 version and attaches `aedt-launcher-<tag>.zip` to the GitHub Release. Do not attach the zip manually.
- Do not delete, move, or re-push an existing release tag. If a release fails, fix it and release a new patch version.

### Release notes format

- `RELEASE.md` and `RELEASE.ja.md` are embedded in the app and shown in the Release Notes window. Use only the supported Markdown subset: headings (`#` to `###`), bullets (`-`), inline code, and links. Do not use tables or other syntax.
- Keep both files in sync: the same version sections must exist in English and Japanese.

### Release procedure

1. Create a release branch from `main`.
2. Update `RELEASE.md` and `RELEASE.ja.md` in the repository root with the release notes.
3. Update `<Version>` in `aedt-launcher/aedt-launcher.csproj` to match the release.
4. Run `dotnet build` and the test project (`aedt-launcher.Tests`) and confirm they pass.
5. Open a PR and merge it into `main`.
6. Fetch `main`, then create the `vMAJOR.MINOR.PATCH` tag on the merged `main` commit and push it. This runs `.github/workflows/release.yml`.

## Issues

- Write issue titles and bodies in **English** by default. Write the body in Japanese only when the user explicitly asks for it.
- Use the templates in `.github/ISSUE_TEMPLATE/`: `bug_report.yml` for bugs and `feature_request.yml` for enhancements.
- Apply only labels that already exist in the repository. Do not create new labels.
- When an issue came from `memo/improvement-items.md`, record the item number in the issue body and write the body in Japanese, since that memo is written in Japanese. The title stays in English.
- Create an issue only for bugs or work that needs tracking. Keep small notes and ideas in code comments or the memo.
- Close an issue through a commit or PR that includes `Fixes #<number>` (or `Closes #<number>`) in its message.
