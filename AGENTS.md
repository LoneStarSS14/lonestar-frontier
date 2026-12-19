# Agent Guide for LoneStar Sector

This guide is for AI coding agents working in this repository. Human contributors should read [CONTRIBUTING.md](CONTRIBUTING.md) first. AI-assisted work must be reviewed, tested, and understood by the submitting contributor before it is included in a PR.

## Repository overview

LoneStar Sector is a continuation of Coyote Sector, forked from Frontier Station, which is itself based on Space Station 14 and the RobustToolbox engine. The codebase is primarily C# on .NET 10, with YAML prototypes, Fluent localization, RSI assets, and generated maps.

Upstream means Frontier Station unless a task explicitly refers to Space Station 14 or another fork.

| Path | Purpose |
|---|---|
| `Content.Shared/` | Shared components, events, prototypes, and predicted logic |
| `Content.Server/` | Server-authoritative systems and components |
| `Content.Client/` | Client systems, rendering, and XAML UI |
| `Content.Server.Database/` | EF Core database contexts, models, and migrations |
| `Content.Tests/` | NUnit unit tests |
| `Content.IntegrationTests/` | NUnit integration and map tests |
| `Resources/Prototypes/` | YAML prototypes |
| `Resources/Locale/en-US/` | English Fluent localization |
| `Resources/Maps/` | Station, POI, and shuttle maps |
| `Resources/Textures/` | RSI and other texture assets |
| `RobustToolbox/` | Engine submodule; do not edit |

## Where LoneStar content belongs

New LoneStar or Coyote-originated content should use this repository's fork folders. The established LoneStar-specific folders are `_LoneStar` and `_LS`; some older Coyote content remains in `_CS`.

- C#:
  - `Content.Server/_LoneStar/<Feature>/`
  - `Content.Shared/_LoneStar/<Feature>/`
  - `Content.Client/_LoneStar/<Feature>/`
- Content:
  - `Resources/Prototypes/_LoneStar/`
  - `Resources/Locale/en-US/_LoneStar/`
  - `Resources/Textures/_LoneStar/`
  - `Resources/Audio/_LoneStar/`
  - `Resources/Maps/_LoneStar/`

Mirror existing namespaces and folder names. For example, use `namespace Content.Server._LoneStar.Balance;` for a server implementation beneath `_LoneStar`.

Search before creating a feature. This repository contains many ported fork implementations, including `_NF`, `_DV`, `_CS`, `_Mono`, `_EE`, `_Floof`, `_Goobstation`, and many others. If a feature already belongs to one of those source folders, extend it there rather than duplicating an independent LoneStar implementation.

Ported code must remain attributable to the fork or repository it came from. Check `LEGAL.md` before introducing code or assets from a new source.

## Changes to upstream or ported files

Mark C#, YAML, and FTL changes outside a LoneStar-owned folder clearly enough for future upstream merges to identify the change. Use the fewest markers that make its boundaries clear; do not comment every line of a coherent block or explain decisions already covered by git history or the PR.

- For a cherry-pick, keep the original code and attribution intact. Identify the source PR or commit once in the relevant comment rather than repeating it on every line; distinguish any LoneStar-specific adaptations from the imported change.
- When reverting a change or restoring previously existing code, preserve the restored code's existing markers and attribution. Do not add a new marker to every restored line merely because it appears as an addition in the diff; mark any new LoneStar-specific changes separately.

For C#:

- For a small inline change, use `// LoneStar`.
- For a block of added code, use:

  ```cs
  // LoneStar start
  // code added or changed for LoneStar
  // LoneStar end
  ```

- Prefer a `partial` class in an `_LoneStar` folder for substantial additions to an upstream class.
- When cherry-picking a specific upstream PR or commit, include its reference in the relevant comment, once per coherent change.
- Do not modify `RobustToolbox/`. If a change accidentally adds it to the diff, revert the submodule before committing.

For YAML:

- Add `# LoneStar` at the end of a single changed or added component/data field.
- Use `# LoneStar below` before a block of nearby edits.
- For large, deliberate edits to a prototype file, a top-of-file `## LoneStar:` summary is acceptable.
- Keep comments restrained: git blame and the PR explain reasoning.
- When changing a value, leave enough context for future conflict resolution.

For Fluent:

- FTL values cannot use inline comments. Put the LoneStar comment on the line above the changed value.
- Use `# LoneStar start` and `# LoneStar end` for blocks.

Examples:

```yml
- type: Clothing # LoneStar
```

```cs
// LoneStar start
stamp.StampedColor = state.Color;
// LoneStar end
```

```ftl
# LoneStar: Updated role name
role-name = Updated Role
```

## Coding conventions

- Match the surrounding file; do not perform unrelated reformatting or cleanup.
- C# uses file-scoped namespaces and 4-space indentation. YAML and project XML use 2-space indentation.
- Private instance fields use `_camelCase`; follow existing `.editorconfig` naming and formatting rules.
- Components are data containers: `[RegisterComponent]`, data fields, and network state fields where needed.
- Game logic belongs in an `EntitySystem`. Subscribe in `Initialize()`.
- Use existing APIs and dependency injection patterns. Avoid inventing APIs or replacing working helpers.
- Shared code must not reference `Content.Server` or `Content.Client`.
- Put gameplay-sensitive feedback and player prediction in shared code when appropriate. Keep database, inventory grants, item spawns, economy changes, and other server-authoritative effects server-side.
- UI should follow the repository's XAML and `BoundUserInterface` patterns. Shared code owns keys, state, and messages; server code validates incoming UI messages.
- Search callers and nearby tests before changing public components, events, or data fields.

## Content conventions

- Never hardcode player-facing text. Add a key in `Resources/Locale/en-US/`, normally under `_LoneStar` for new LoneStar strings, and retrieve it with `Loc.GetString("key")`.
- Prototype IDs use PascalCase. Prefer existing parents and abstract prototypes instead of repeating components.
- Renaming prototype IDs, components, or `DataField` names can break maps and saved data. Search all uses, including maps, and call out the rename under Breaking changes in the PR.
- RSI assets require correct `meta.json` license and copyright metadata. Sounds require `attributions.yml` entries.
- AI-generated art, sprites, or audio are not allowed except for clearly marked debug or administrative assets.
- Do not hand-edit or reformat large generated map YAML. Ask before touching a map and check open PRs for competing map edits.

## Ships and points of interest

New ship submissions should follow the upstream ship submission guidance and preferably receive Discord review before submission.

- New vessels use `VesselPrototype` in `Resources/Prototypes/_NF/Shipyard/` or the appropriate existing fork folder unless the repository explicitly defines a LoneStar-specific location.
- Points of interest use `PointOfInterestPrototype` in `Resources/Prototypes/_NF/PointsOfInterest/` or the appropriate existing fork folder.
- LoneStar ship and POI maps belong under `Resources/Maps/_LoneStar/`.
- Check existing prototypes and open PRs before adding or editing a vessel or POI. Map merge conflicts are especially hazardous.

## Database changes

Schema changes require migrations for both SQLite and PostgreSQL. Run commands from `Content.Server.Database/`:

```powershell
.\add-migration.ps1 <MigrationName>
```

Or use:

```sh
./add-migration.sh <MigrationName>
```

Never edit or remove an existing migration.

## Build and test

Initialize dependencies first:

```powershell
python RUN_THIS.py
git submodule update --init --recursive
```

The repository CI uses .NET 10. Restore and build with:

```powershell
dotnet restore
dotnet build --configuration DebugOpt --no-restore /m
```

Use the smallest test or linter that covers the change:

| Change | Validation |
|---|---|
| C# | Build, then run `dotnet test --no-build --configuration DebugOpt Content.Tests/Content.Tests.csproj -- NUnit.ConsoleOut=0` |
| Gameplay systems, prototypes, or maps | Run the relevant integration tests, with `NUnit.MapWarningTo=Failed` for map-sensitive changes |
| Prototype YAML | `dotnet run --project Content.YAMLLinter/Content.YAMLLinter.csproj --configuration Release --no-build` |
| Shipyard behavior | Integration filter `FullyQualifiedName~ShipyardTest` |
| RSI assets | `python RobustToolbox/Schemas/validate_rsis.py Resources/` |
| Map files | Run integration map tests or the CI YAML schema validator using `RobustToolbox/Schemas/mapfile.yml` |

Do not leave newly created small or ad-hoc unit tests in the change. If a temporary test helps verify a fix, remove it after running it. Do not include newly created tests in commits unless the user explicitly asks for integration tests; preserve or update existing tests when the task requires it.

CI additionally runs the full integration suite with Shipyard tests excluded from the general workflow. Run the narrowest relevant suite while iterating, then escalate to broader tests for shared or high-risk changes.

To run the game locally:

```sh
./runserver.sh
./runclient.sh
```

On Windows, the `.bat` equivalents are available if needed.

## Pull requests

Do not submit web-edited changes. Keep each PR focused on one feature or fix.

Use `.github/PULL_REQUEST_TEMPLATE.md` and fill out:

- About the PR
- Why / Balance
- Technical details
- How to test
- Media
- Requirements
- Breaking changes
- Changelog

Include media for visible in-game changes. Small fixes and refactors may omit media.

Player-visible changes require a changelog block:

```text
:cl:
- add: Added fun!
- tweak: Changed fun!
- fix: Fixed fun!
- remove: Removed fun!
```

Do not edit `Resources/Changelog/*.yml` by hand. Recent changelog updates are generated by CI and bot commits.

Before submitting, inspect the complete diff for unintended formatting, unrelated commits, line-ending changes, submodule changes, and accidental `RobustToolbox` modifications.

## Working style

- Read the code and its callers before editing.
- Search for existing implementations before designing a new one.
- Make the smallest change that solves the task.
- Do not commit, push, amend history, or open a PR unless the contributor asks.
- Do not revert or overwrite unrelated dirty work. Check `git status` and isolate the task's files.
- Report what changed, checks run and their results, and any verification you could not perform.
