# Contributing

## Formatting

```bash
# Format all C# code (REQUIRED before committing)
dotnet format

# Verify formatting (used in CI)
dotnet format --verify-no-changes
```

All PRs must pass `dotnet format --verify-no-changes` in CI or they will be rejected.

### Anti-Patterns to Avoid

- Don't commit code that fails `dotnet format`
- Don't use real credentials or organization names in examples/docs
- Don't add features without updating documentation
- Don't use tabs for indentation
- Don't ignore logger warnings

## Branching Strategy

This project uses Git Flow. One `v1` branch line serves every supported Umbraco major, because the package is multi-targeted (see below).

### Main Branches

- **`develop/v1`** - Main development branch (protected, default branch)
- **`release/v1`** - Stable release branch for production releases (protected)
- **`beta/v1`** - Beta releases (protected, created only once actually needed)

### Supporting Branches

- **`feature/v1/<feature-name>`** - New features
  - Branch from: `develop/v1`
  - Merge back into: `develop/v1`
  - Example: `feature/v1/add-thing`

- **`hotfix/v1/<fix-name>`** - Urgent production fixes
  - Branch from: `release/v1`
  - Merge back into: `release/v1` and `develop/v1`
  - Example: `hotfix/v1/fix-null-reference`

### Branching Workflow

```bash
# Create a feature branch
git checkout develop/v1
git pull origin develop/v1
git checkout -b feature/v1/my-new-feature

# Work on your feature, commit regularly
git add .
git commit -m "feat: add new feature"

# Push your branch
git push -u origin feature/v1/my-new-feature

# Create a pull request to develop/v1
```

## Supporting Umbraco 17, 18 and 19

One codebase and one branch line serve all three majors. The package project targets `net10.0;net11.0`, and NuGet
picks one build per .NET version: the `net10.0` build serves Umbraco 17 and 18, the `net11.0` build serves Umbraco 19.

- Each build compiles against the lowest Umbraco version it supports (17.9 and 19.0), and its NuGet dependency range
  stops at the next .NET version's major (`[17.9.0,19.0.0)` and `[19.0.0,20.0.0)`).
- The version sets live in `Directory.Packages.props`, selected by the `UmbracoMajor` property. It defaults from the
  target framework. Pass `-p:UmbracoMajor=18` to build or test the `net10.0` build against Umbraco 18.
- `global.json` rolls forward to the newest installed SDK, so the .NET 11 SDK is needed to build the `net11.0` target.

```bash
# Unit tests: net10.0 against Umbraco 17, and net11.0 against Umbraco 19
dotnet test tests/Crumpled.UmbracoHostedMcp.ExternalLogin.Tests

# The net10.0 build against Umbraco 18
dotnet test tests/Crumpled.UmbracoHostedMcp.ExternalLogin.Tests --framework net10.0 -p:UmbracoMajor=18
```

CI runs both. The DemoSite is a `net10.0` Umbraco 17 site.

Keep the code free of calls that exist in only one major. If a future Umbraco major needs code that cannot be shared,
isolate it behind one method with a file per major and exclude the other with a `Compile Remove` condition on
`UmbracoMajor` in the `.csproj`. A separate branch line is only worth creating for a change that cannot be shared at
all, such as a different package ID or a dropped dependency.

## Commit Messages

This project uses [Conventional Commits](https://www.conventionalcommits.org/) for automated versioning and
changelog generation via semantic-release.

Format: `<type>[optional scope]: <description>`

Common types: `feat` (minor bump), `fix` (patch bump), `chore`/`refactor`/`style`/`test`/`build`/`ci`/`docs`/`perf`/`deps`
(patch bump). A `BREAKING CHANGE:` footer (or `!` after the type) triggers a major bump.

**Never start a line of a commit body with the words `BREAKING CHANGE`** unless the change really is breaking. The
parser treats *any* line beginning `BREAKING CHANGE` (with or without a colon) as a breaking-change note, so even a
sentence like "BREAKING CHANGE footers are now recognised" in a body forces a major release and adds a bogus
"BREAKING CHANGES" section to the release notes. Mention it mid-sentence or in the subject instead (e.g. "treat
breaking changes as major releases"). Once such a commit is pushed it can only be fixed by rewording it and
force-pushing, which is why it's worth checking the message before you push.
