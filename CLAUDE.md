# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

A collection of .NET command-line tools for developer tasks, each published as a NuGet `dotnet tool`
(`create-guid`, `dev-killport`, `dev-log`, `dev-password`, `dev-pomo`, `json-minify`, and `nu-port` from
`D20Tek.NuGet.Portfolio`). Packages use the root `README.md` (`Directory.Build.props`), except `nu-port`, whose csproj
swaps in its own; each tool also has its own README in its project folder.

## Commands

```bash
dotnet build                     # build the whole solution (cli-tools.sln)
dotnet test                      # run all tests (single MSTest project: tests/D20Tek.Tools.UnitTests)
dotnet test --filter "FullyQualifiedName~DevLog"                    # tests for one tool
dotnet test --filter "FullyQualifiedName~AddEntryCommandTests"      # one test class
dotnet test --filter "Name=Execute_WithValidProject_NoAccomplishments_ReturnsSuccess"  # one test
dotnet run --project src/D20Tek.Tools.DevLog -- add MyProject       # run a tool with args
```

- `TreatWarningsAsErrors` is on for every project (`Directory.Build.props`), so warnings break the build.
- Package versions are centrally managed in `Directory.Packages.props`; `PackageReference` entries in csproj files
  have no `Version`.
- Most tools target `net10.0`; `CreateGuid` and `Tools.Common` multi-target `net9.0;net10.0`.
- Release: pushing a `vX.Y.Z` tag on a commit in `main` triggers `.github/workflows/nuget-release.yml`, which packs
  all packable projects with that version and publishes to GitHub Packages and nuget.org. Notable changes go in
  `CHANGELOG.md`.
- To test a tool package locally, do what the release does: `dotnet build -c Release /p:Version=<v>`, then
  `dotnet pack -c Release /p:Version=<v> --no-build --output <dir>` (`GeneratePackageOnBuild` breaks a bare `pack`),
  and `dotnet tool install <id> --tool-path <dir> --add-source <dir> --version <v>`.

## Architecture

Every tool follows the same shape, built on `D20Tek.Spectre.Console.Extensions` (Spectre.Console.Cli + DI) and
`D20Tek.Functional` (`Result<T>`, `Error`):

- **`Program.cs`** — `new CommandAppBuilder().WithDIContainer().WithStartup<Startup>()...RunAsync(args)`. Tools with
  an interactive mode register an `InteractiveCommand` as the default command (prompt loop over sub-commands).
- **`Startup.cs`** — a `StartupBase` subclass: `ConfigureCommands` registers commands with alias/description/examples
  (`config.ValidateExamples()` is on, so examples must parse); `ConfigureServices` registers services.
- **`Commands/`** — Spectre `Command<TSettings>` classes with a nested `Settings` class. `Execute` is a `Result<T>`
  pipeline (`.Bind/.Map/.Iter`) ending in `.Render(console, successMessage)` from
  `D20Tek.Tools.Common.Controls.ResultPresenter`, which prints Success/Error markup and returns exit code 0 / -1.
- **`Services/`** — domain logic behind interfaces; file I/O goes through `IFileSystemAdapter` (in `Tools.Common`)
  so it can be faked in tests.
- **`Constants.cs`** — all user-facing strings, markup, and a nested `Errors` class of `Error.Validation/NotFound`
  values. Tests assert against these constants.
- **`GlobalUsings.cs`** per project.

`D20Tek.Tools.Common` holds shared console extensions, `ResultPresenter`, `CommandHeader`, and the file-system adapter.

`D20Tek.NuGet.Portfolio` is structured differently: vertical-slice `Features/` folders, EF Core + SQLite
in `Persistence/` with migrations applied on startup (`AppServiceCollection`), and `NuGetSearchClient`, which reads
the search URL from the NuGet service index and queries by package id or by owner (packages with an `Owner` are
fetched with one query per owner). The index lists a search endpoint per region; once per client, it reads each
region's undocumented `/search/diag` (`AuxiliaryFiles.Downloads.LastModified`, 10-second `DiagnosticsTimeout`)
and queries the freshest region, falling back to the first (primary) when none answer. `GetDownloadsUpdatedAsync`
exposes that time, which `snapshot add` saves on `SnapshotRuns` with an `IsStale` flag (`DownloadResults.IsStale`).
Its tests use `RoutingHttpMessageHandler` (`.Slow()` delays a route); command tests fake
`INuGetSearchClient` (`FakeNuGetSearchClient`, `MappedNuGetSearchClient`). The database is `%LOCALAPPDATA%\d20Tek\nu-port\nu-port.db`,
overridable with the `NU_PORT_DB` environment variable (`DatabaseLocation`); tests must never use the default path,
so they pass a `TempDatabaseFile` connection string or use the in-memory `InMemoryDbContext`. `AppContextFactory`
is the design-time factory for migrations. Work in progress is tracked in `plans/nu-port-completion-plan.md`.

Collections are playlists: each NuGet package is tracked once (`TrackedPackages.PackageId` is unique, `NOCASE`)
and owns its snapshots, while `CollectionPackages` links packages to any number of collections. Deleting a
collection removes only links. In tests, build packages with `TestPackage.Create("Id", collectionIds...)`;
`InMemoryDbContext.InitializeDatabase` saves collections first so those links resolve. When a migration changes
existing data, check `Up` runs data steps before EF's column drops, and test it from the previous migration
(see `AppDbContextTests`).

Snapshots: `snapshot add --all --quiet` is the unattended daily run (exit 0 / 1 partial / -1). Each run saves
package totals, writes a `PackageVersionSnapshots` row only when a version's count changed since its last row,
and appends a `SnapshotRuns` record (`AddSnapshotCommand`, `AppDbSnapshotOperations.SaveDownloadResults`).
Package totals come from `totalDownloads`, never from summing versions, because unlisted versions are left out.

Schedule: `schedule install|status|remove` (`Features/Schedule`) go through `ISnapshotScheduler`, picked by OS in
`SnapshotScheduler.Create`: `WindowsTaskScheduler` (`schtasks` with task XML, run via `conhost.exe --headless`;
the start time carries the local UTC offset, because some Windows builds read one without an offset as UTC),
`SystemdScheduler` (user units), and `CronScheduler` (prints a crontab line; never edits the crontab). They run
external commands through `IProcessRunner`, which tests replace with `FakeProcessRunner`; command tests use
`FakeSnapshotScheduler` and a test `ScheduleHost`. Never run `schedule install` from tests or a build folder
against the real machine without asking: it registers a real scheduled task.

Trend views: `snapshot week|month|year` (`TrendViewCommand`, one subclass per `TrendView`) load each package's
history (`GetPackageHistories`) and run the pure `Domain/Trends/DownloadTrendCalculator`. Periods step back from
the latest date by a count (`TrendPeriod.StepBack(date, n)`) so month ends do not drift. `Sparkline` is a
NuPort-free Spectre renderable with an ASCII fallback. `SnapshotScope` resolves `-c` / `--all` for snapshot commands.
`dashboard` (`dash`, `Features/Dashboard`) reuses the same trends; `DashboardLayout` drops `vs prev`, `+1d`, then the
trend column until the table fits `console.Profile.Width`. Command tests set `context.Console.Profile.Width` and
`.Capabilities.Unicode` to exercise these paths.
`package show` adds `ColumnChart` (daily gains) and per-version gains from `VersionTrendCalculator`; version rows
are sparse, so a version's count carries forward from its newest row. `package versions` (`PackageVersionsCommand`)
tables every version from `VersionTrendCalculator.Summarize`, ending on the package's latest snapshot, and orders
versions with `VersionComparer` (SemVer-style). Both package commands share `-p`/`-i`/`-d` via `PackageSettings`.

Add migrations with the repo-local tool (`dotnet tool restore` first):

```bash
dotnet ef migrations add <Name> --project src/D20Tek.NuGet.Portfolio --output-dir Persistence/Migrations
```

Mark new migration classes `[ExcludeFromCodeCoverage]` like the existing ones.

### Tests

- One test project with a folder per tool (`tests/D20Tek.Tools.UnitTests/<Tool>/`); tools expose internals via
  `InternalsVisibleTo`.
- Command tests run the real Spectre app in-process via `CommandAppBuilderTestContext` (from
  `D20Tek.Spectre.Console.Extensions.Testing`): a per-tool `TestContextFactory` builds it with a `ServiceCollection`
  of fakes (`Fakes/` folder, often a `FakeStartup`), tests push input with `context.Console.TestInput` and call
  `context.Run([...])`, then assert on `ExitCode` and `Output`.
- Tests run in parallel at method level (`MSTestSettings.cs`); `End2EndTests` classes are marked `[DoNotParallelize]`
  because they share real console/file state — do the same for any new E2E tests.

## Conventions (from `.github/copilot-instructions.md`)

- When completing tasks from a `plans/*-tasks.md` file, update that task's status in the file.
- Aim for near-100% block coverage; test all branches.
- When tests fail, fix production code to match intended behavior rather than changing test expectations.
- Max line length 120. Keep parameter/argument lists on one line if they fit; otherwise one per line.
- No `#region`s. No XML doc comments on methods unless requested.
- Tests: lowercase `// arrange`, `// act`, `// assert` comments, with assert separated from act (except when asserting
  an exception).
- Use MSTest 4 APIs: `Assert.ThrowsExactly<T>` (not `ThrowsException`), `Assert.HasCount(n, collection)` (not
  `AreEqual(n, collection.Count)`).
- Record-type tests: a constructor test, one `With` test (change all properties, `AreNotSame`), and
  equality/inequality tests; only add more for custom methods. (The Copilot rules cite a `DocumentDataTests` template,
  but it doesn't exist in this repo.)
- If a test class has more than 12 normal tests, put exception tests in a separate `<Class>Tests.Exceptions.cs` file.
