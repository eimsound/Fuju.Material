# Working on Fuju.Material

Fuju.Material is the Material 3 Expressive design for Fuju: tokens, theme and controls, built on Fuju's public API from
the packages on nuget.org. Fuju, its rules in full and its documentation are in
[eimsound/Fuju](https://github.com/eimsound/Fuju); its `AGENTS.md` governs where this file says nothing. Where a rule
answers a question, act on it instead of asking.

- **Fuju's public API only.** What the package needs from Fuju and cannot get through it is a change to Fuju, made in
  its repository and released; it is not worked around here. The version of Fuju everything builds against is the
  version of `Fuju.Sdk` in `global.json`, and nowhere else.
- **Compose is the reference.** Behaviour, geometry, colours and motion follow androidx.compose.material3 1.5.0 (and
  foundation 1.12.0) as their source reads, not as remembered. A value or behaviour taken from it carries a
  `// Source:` comment naming the file and symbol; one the package decides itself carries `// Ours:` and the reason.
- **Deviations are written down.** Where the package cannot or does not do what Compose does, the README's "Scope and
  parity" says so; what it needs from Fuju to close the gap is reported to Fuju's maintainers.
- **Fuju's defaults stand.** Where Compose behaves differently from Fuju's own default (how nested scrollers share a
  gesture, for example), the package keeps Fuju's and writes the difference down. Fuju may gain an option for it; its
  default does not change for this package.
- **A layout measures each child once a pass.** A Debug build of Fuju throws when a child is measured twice; the
  published packages do not check, so the tests do not catch it.

## Verifying a change

- Build the test project and run the tests the change touches, filtered; run the whole suite at the end of the work:
  `dotnet build tests/Fuju.Material.Tests -p:FujuNativeEnabled=false`, then
  `dotnet test --project tests/Fuju.Material.Tests --no-build -p:FujuNativeEnabled=false -- --filter "FullyQualifiedName~Name"`.
- A new test fails when its fix is reverted. Probes and captures run outside the repository and are deleted.
- What a test cannot show (hover from a real pointer, real fonts, a real window) is checked in the gallery,
  `samples/MaterialGallery`, before it is called done.
- Report the automated checks relevant to this change and any that could not run. Leave visual checks and
  physical hardware out of reports and task lists unless the owner requests them.

## Shipping

Commit to `main` with one-line imperative messages. `.github/workflows/build.yml` builds each push on Linux arm64 and
runs the tests once, as Native AOT executables. The packages are published by `.github/workflows/release.yml`, started
by hand with a version suffix and "publish" ticked, through nuget.org trusted publishing, from a commit on `main` that
"Build and test" passed on; only when the owner asks for a release.
