# NuPort (`nu-port`) - Completion Plan

> Status: Done - slices 1 through 9 built and checked; the scheduled Windows task ran on 2026-12-25, 26, and 27
> Date: 2026-12-23
> Project: `src/D20Tek.NuGet.Portfolio`
> Builds on: `src/D20Tek.NuGet.Portfolio/remaining-tasks.md` (mapped in section 7; the file was removed in slice 8)

## 1. Goal

Track NuGet download numbers automatically every day, and show totals, deltas, and trends clearly in
the terminal.

NuPort is done when:

- A daily scheduled run records every tracked package with no prompts.
- A missed day, a failed lookup, or a repeated run never corrupts or loses history.
- One command shows how the whole portfolio is doing: totals, 1-day and 7-day gains, and trend.
- Week, month, and year views show gains, not only cumulative counts.
- The data can be exported.

**Estimate:** ten slices (slice 2 was split into 2a and 2b, and slice 9 adds the schedule commands), about
two days of work at the recent MythWeaver pace of roughly five slices a day. Slices 1 to 3 come first,
because the NuGet search API returns only current totals. A day without a snapshot can't be filled in later.
Slice 9 only needs slice 3, so it can move earlier if days are being missed.

## 2. Current state

These findings come from reading the code. Nothing was run, so slice 1 starts by reproducing each
problem with a failing test.

### 2.1 What works today

| Area | State |
|---|---|
| Collections and tracked packages | Add, edit, delete, and list, with tests |
| Current downloads | By package, by collection, and for all packages, with tests |
| Snapshots | Add, delete by date, and list today, with tests. The week view exists but is untested |
| Storage | EF Core and SQLite, with migrations |
| Interactive mode | Working |
| .NET 10 | Done (task 0 in `remaining-tasks.md` is out of date) |

### 2.2 Problems to fix

| # | Problem | Where | Effect |
|---|---|---|---|
| P1 | Existing snapshots are matched by date only, not by package | `AppDbSnapshotOperations.GetSnapshotByDate` | A second run on the same day, or a run for a second collection, writes every count to one row. The console output still looks right |
| P2 | The database path is relative (`Data Source=nu-port.db`) | `Persistence/DependencyInjection.cs` | The database used depends on the working directory, so a scheduled run can create a new, empty one |
| P3 | One failed lookup ends the run | `DownloadsHelper.RetrieveDownloadSnapshots` | Nothing is saved for any package |
| P4 | Zero downloads is treated as an error | `NuGetScrapingClient`, `PackageSnapshotEntity` | A newly published package triggers P3 |
| P5 | Totals add up every row in the range | `DownloadsTableBuilder.WithTotals`, used by the week view | Cumulative counts are added once per day, so the total is several times too high |
| P6 | Deleting a package that has snapshots probably fails | `PackageSnapshotConfiguration` sets `NoAction`, while `TrackedPackageConfiguration` sets `Cascade`; the latest migration has no cascade | Foreign key error for the package, and for a collection that contains it |
| P7 | Console logging is on at `Information` | `AppServiceCollection` | EF Core and HTTP messages can mix with command output |
| P8 | The scraper sums the package page's version table, which lists only the newest 20 versions | `NuGetScrapingClient` | Packages with more than 20 versions are undercounted. Found 2026-12-23: `d20tek-dicenotation` read 6,864 against 11,696 on nuget.org. Fixed in slice 2b: the search API total now matches nuget.org (11,696 on 2026-12-23) |

The current tests miss P1 because each one saves either on an empty date, or over a single existing
snapshot that belongs to the same package.

### 2.3 What is missing

- Collecting every package with one command, and a schedule to run it.
- Any delta, growth, or trend calculation.
- Month and year views, a dashboard, and a single-package view.
- Export.
- Packaging. The project has `PackAsTool` and `IsPackable` set to `false`.

## 3. Design

### 3.1 Data source: one search query per owner

NuPort currently downloads and parses one nuget.org page per package. The NuGet search API can return
all of an owner's packages in one request:

```
GET {SearchQueryService}?q=owner:DarthPedro&take=1000&prerelease=true&semVerLevel=2.0.0
```

Checked on 2026-12-23: this reports 52 hits for `DarthPedro`, the same number as the nuget.org
profile page. Each result has `id`, `totalDownloads`, and a `versions` array with downloads per version.

- Get the search URL from the service index (`https://api.nuget.org/v3/index.json`) instead of
  hard-coding a search host.
- Packages with a known owner are fetched with one query per owner. Other packages are looked up one at
  a time with `packageid:`, as `NuGetSearchClient` already does.
- `NuGetScrapingClient` is removed once the new client is in use, along with `HtmlAgilityPack`.
- nuget.org limits `take` to 1,000, which is enough here.
- Unlisted packages don't appear in search results. Report them as not found, keep their history, and
  never record a zero for them.

As built in slice 2b (the record is `NuGetPackageDownloads` because `PackageDownloads` is already a feature
namespace):

```csharp
public sealed record VersionDownloads(string Version, long Downloads);

public sealed record NuGetPackageDownloads(string PackageId, string[] Owners, long Total, VersionDownloads[] Versions);

public interface INuGetSearchClient
{
    Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default);

    Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default);
}
```

### 3.2 Storage

- **Location:** `nu-port.db` in a `d20Tek/nu-port` folder under `Environment.SpecialFolder.LocalApplicationData`.
  A `NU_PORT_DB` environment variable overrides it.
- **Tests must use the override.** The test run already creates a `nu-port.db` in its output folder. With
  the new default location, it would open the real database instead.
- **Old databases aren't moved automatically.** The only populated one found is
  `bin/Debug/net9.0/nu-port.db`, with two packages for 2025-07-18. Copy it by hand if that day is worth keeping.

**Collections are playlists.** Each NuGet package is tracked once, and its snapshots belong to the
package, so there is one set of download numbers per package. A collection is a list that links to
packages, and a package can be in any number of collections, or in none. For example, an author's list can
hold all of their packages while a "BlazorComponents" list holds a few of the same ones, and both show the
same numbers. A collection's total sums its members, and the portfolio total sums distinct tracked
packages, so nothing is counted twice.

```
Collections        CollectionPackages            TrackedPackages              PackageSnapshots
-----------        ------------------            ---------------              ----------------
Id          ◄────  CollectionId                  Id                    ◄────  TrackedPackageId
Name               TrackedPackageId  ─────────►  PackageId (unique,           SnapshotDate
                                                   ignoring case)             Downloads
                                                 Owner, DateAdded
```

Schema changes:

| Change | Reason |
|---|---|
| Unique index on `PackageSnapshots (TrackedPackageId, SnapshotDate)` | The database enforces one row per package per day (P1) |
| Cascade delete from tracked package to snapshots, set in one configuration | Deleting a package works (P6) |
| New `CollectionPackages (CollectionId, TrackedPackageId)` replaces `TrackedPackages.CollectionId` | Collections are playlists. Deleting a collection removes only its links; deleting a package removes it from every collection |
| Unique, case-insensitive index on `TrackedPackages.PackageId` | One set of numbers per package. The migration merges any duplicates first, keeping the oldest row and moving links and snapshots onto it |
| `TrackedPackages.Owner` (nullable) | Groups packages into owner queries |
| New `PackageVersionSnapshots (TrackedPackageId, Version, SnapshotDate, Downloads)` | Release adoption history (decision D1) |

Version rows are written only when a count has changed since that version's last saved row, which keeps
the table small.

### 3.3 Collecting snapshots

`snapshot add --all` runs without prompts:

1. Load all tracked packages and group them by owner.
2. Fetch each group, then look up the packages with no owner.
3. Upsert by package and date. Running twice in a day updates that day's rows.
4. Save every package that succeeded, even if others failed.
5. Print a one-line summary, and list any failures.

| Exit code | Meaning |
|---|---|
| `0` | Every package was saved |
| `1` | Some packages were saved, and some failed |
| `-1` | Nothing was saved |

### 3.4 Delta rules

All calculations go in one pure class, `DownloadTrendCalculator`, with no console or database access.

| Value | Rule |
|---|---|
| Latest | The newest snapshot on or before the report date |
| Gain over N days | Latest minus the baseline: the newest snapshot on or before N days before Latest |
| Inexact baseline | If the baseline is older than exactly N days, show the gain with `~` |
| No baseline | Show `-`, never `0` |
| Change against the previous period | `(gain - previous gain) / previous gain`. Show `-` when the previous gain is missing, zero, or negative |
| Previous gain | The baseline minus the newest snapshot on or before two periods before Latest. Missing when that snapshot is not older than the baseline |
| Decreases | Show negative gains as they are. Don't clamp them to zero |
| Portfolio total | The sum of each package's Latest. Never a sum across dates (P5) |
| Portfolio gain | The sum over packages that have a baseline, noting how many were left out |
| Gain series | One gain per cell (oldest first) for sparklines. A cell with no snapshot inside it, or no snapshot before it, is missing |

A 7-day gain needs 8 daily snapshots, which is the range `DateRange.ForWeekEnding` already returns.

Periods step back from Latest by a count (`AddMonths(-2)`, not `AddMonths(-1)` twice), so month ends do not
drift: on Mar 31, the month baselines are Feb 28 and Jan 31.

Per-version gains (`VersionTrendCalculator`): a version's count on a day is its newest row on or before that day.
A version with no row before the window counts from 0 when the package's version history began earlier (a new
release). When the history began inside the window, gains are measured from the history's first day and the
view says so.

**Example:** with 1,000 on Dec 10, 1,095 on Dec 17, and 1,229 on Dec 24, the 7-day gain on Dec 24 is 134.
The previous gain is 95, so the change is +41%.

### 3.5 Commands

| Command | Purpose | Slice |
|---|---|---|
| `collection add-package --id <id> --package-id <nuget id>` | Add a tracked package to a collection, tracking it first if needed | 2a |
| `collection remove-package --id <id> --package-id <nuget id>` | Remove a package from a collection. Its history is kept | 2a |
| `package import --owner <name> [--collection-id <id>]` | Track all of an owner's packages, skipping any already tracked, and optionally add them to a collection | 2b |
| `snapshot add --all [--quiet]` | Save today's counts for every package | 3 |
| `snapshot week`, `month`, `year` | Gains and trends for a collection, or `--all` | 5 |
| `dashboard` (alias `dash`) | Portfolio overview | 6 |
| `package show --id <id>` | One package in detail | 7 |
| `snapshot export --format csv\|json --output <file>` | Export history | 8 |
| `schedule install [--time HH:mm]`, `schedule status`, `schedule remove` | Set up, check, or remove the daily snapshot | 9 |

Existing commands and aliases stay the same, except for these changes in slice 2a:

- `package add`: `--collection-id` becomes optional. Adding a package that is already tracked only adds it
  to the collection.
- `package edit`: no longer moves a package between collections. It edits the package id (and the owner,
  from slice 2b).
- `package list`: shows every collection a package is in.
- `collection delete`: removes only the list. Packages and their history are kept.
- `snapshot delete`: snapshots are shared between collections, so it states how many packages are affected.

### 3.6 Visuals

All numbers below are made up.

**Dashboard**

```
Portfolio   52 packages   219,455 downloads   +143 today   +1,012 this week

Package                         Total    +1d    +7d   vs prev   8 weeks
Spectre.Console.Extensions     24,087    +38   +291   ▲  12%    ▂▃▂▄▅▄▆█
d20tek-dicenotation            11,696    +22   +134   ▲  41%    ▁▁▂▂▃▅▇█
D20Tek.Functional               8,664     +9    +71   ▼   8%    ▆▅▅▄▄▃▃▂

Top gainers this week
Spectre.Console.Extensions  ██████████████████████ 291
d20tek-dicenotation         ██████████ 134
D20Tek.Functional           █████ 71
```

**Package detail**

```
d20tek-dicenotation     11,696 total     +134 this week     ▲ 41%

Daily gains, last 14 days
  30 ┤                                   █
  20 ┤       █           █   █       █   █
  10 ┤   █   █   █       █   █   █   █   █
   0 ┼────────────────────────────────────

Downloads by version, last 7 days
5.2.2  ██████████████████ 88
5.2.1  ██████ 31
other  ███ 15
```

Rendering rules:

- **Tables and bars** use Spectre.Console's `Table` and `BarChart`.
- **Sparkline and column chart** are small custom renderables, because no equivalent was found in the
  Spectre.Console docs. Build them with no NuPort types, so they can move to
  `D20Tek.Spectre.Console.Extensions` later.
- **Sparklines show gains, not totals.** A cumulative total only climbs, so its shape says very little.
- **Cell size depends on the view:** daily cells for week and month, weekly cells for the dashboard, and
  monthly cells for year. Weekly cells even out weekend dips.
- **Each sparkline has its own scale.** It compares a package with itself, and the numbers compare
  packages with each other.
- **Missing data** is drawn as `·`, not as zero.
- **Color is never the only signal.** Gains and drops also use `▲` and `▼`. Provide an ASCII fallback
  when the terminal has no Unicode support.
- **Narrow terminals** drop columns in this order: `vs prev`, `+1d`, then the trend.

## 4. Plan

Each slice ends with passing tests and something usable.

### Slice 1 - Make snapshots trustworthy

- [x] Write failing tests for P1 to P6: same-day rerun with two packages, a second collection on the same
      day, one failed lookup, a zero count, a multi-day total, and deleting a package that has snapshots
- [x] Match existing snapshots by package and date, and add the unique index
- [x] Return per-package successes and failures instead of stopping at the first failure
- [x] Allow zero downloads
- [x] Total only the latest snapshot per package
- [x] Set cascade delete in one configuration, and add the migration
- [x] Move the database to the user profile, with a `NU_PORT_DB` override. Tests pass their own temporary
      database to `AppServiceCollection.Initialize` instead, because environment variables are shared by
      parallel tests
- [x] Limit framework logging to warnings

**Done when:** running `snapshot add` twice, from two different folders, leaves one correct row per package.

### Slice 2a - Collections as playlists

- [x] Replace `TrackedPackages.CollectionId` with a `CollectionPackages` link table, and make
      `TrackedPackages.PackageId` unique without regard to case
- [x] Migration: copy existing collection links, merge duplicate packages (links and snapshots), then drop
      the old column. Test it against a database at the previous migration
- [x] `package add` with an optional collection, rejecting or reusing an existing package id
- [x] `collection add-package` and `collection remove-package`
- [x] `package edit`, `package list`, `collection delete`, and `snapshot delete` changes from section 3.5
- [x] Collection queries (current downloads, snapshots) go through the link table

**Done when:** one package can be in two collections, both show the same numbers, and deleting either
collection keeps the package and its history.

### Slice 2b - Fetch by owner and import

- [x] New search client with owner and single-package lookups, using the service index. Fixes P8: add a
      test with a package that has more than 20 versions, and check `d20tek-dicenotation` against nuget.org
- [x] Add `Owner` to tracked packages, with a migration, and `--owner` on `package add` and `package edit`
- [x] Collect by owner: one query per owner, with a single lookup as a fallback
- [x] `package import --owner`, matching existing package ids without regard to case, filling in a missing
      owner on packages already tracked, and optionally adding them to a collection
- [x] Remove the scraping client and `HtmlAgilityPack`

**Done when:** `get-current` matches nuget.org for `d20tek-dicenotation`, and
`package import --owner DarthPedro --collection-id 1` tracks all 52 packages, and running it again adds none.

### Slice 3 - Automatic daily collection

- [x] `snapshot add --all`, with `--quiet` and the exit codes in section 3.3
- [x] Save version downloads (decision D1), writing a row only when a version's count changes
- [x] Record every `snapshot add` run in a `SnapshotRuns` table (start time, scope, saved, failed, versions
      changed, errors), so unattended runs can be checked later and slice 9's `schedule status` can show
      the last result

**Done when:** `snapshot add --all --quiet` saves every tracked package with no prompts, prints nothing on
success, and returns the exit codes in section 3.3. Until slice 9, run it by hand once a day.

### Slice 4 - Delta calculations

- [x] `DownloadTrendCalculator`, following section 3.4 (`Domain/Trends`), with `GainSeries` for sparklines
- [x] Let tests create snapshots for any date (done in slice 1: `PackageSnapshotEntity.Create` takes a date)
- [x] Tests for missed days, a first day, a decrease, a zero previous gain, and month and year boundaries

**Done when:** every rule in section 3.4 has a test.

### Slice 5 - Week, month, and year views

- [x] Sparkline renderable, with tests (`Features/Helpers/Rendering`, ASCII fallback)
- [x] One shared range view behind `week`, `month`, and `year` (`TrendViewCommand`), replacing `ListWeekByCollectionCommand`
- [x] Remove `[ExcludeFromCodeCoverage]` from the range query and `DateRange` (both deleted: nothing used them)

**Done when:** all three views show totals, gains, change, and trend for a collection or for `--all`.

Views take `-c <id>` or `--all` (shared `SnapshotScope`, same rules as `snapshot add`) and `-d <date>`. Week uses
7 daily cells, month 30 daily cells (assumes a wide terminal until slice 6), and year 12 monthly cells. Rows sort
by gain, largest first.

### Slice 6 - Dashboard

- [x] Portfolio summary line, package table, and top gainers chart (`Features/Dashboard`)
- [x] `--top <n>` (default 15, `0` for all) and `--sort total|day|week|change` (default week), plus `-c <id>` and `-d <date>`
- [x] Narrow-terminal and ASCII behavior (`DashboardLayout` measures the fit; `#` bars when there is no Unicode)

**Done when:** `nu-port dash` shows the whole portfolio, and is readable at 80 columns.

Without `-c`, the dashboard covers every tracked package and never prompts. The package column counts as at
most 32 characters when measuring the fit (longer names are cut with an ellipsis), so at 80 columns only
`vs prev` is dropped. Spectre's `BarChart` draws `█` even without Unicode, so the ASCII path uses a grid of `#`.

### Slice 7 - Package detail

- [x] Column chart renderable, with tests (`ColumnChart`, ASCII fallback)
- [x] `package show` (`-p <nuget id>` or `-i <id>`, `--days 2-60`, `-d <date>`), with daily gains and downloads by version

**Done when:** the uptake of a new release can be seen without opening nuget.org.

The dashboard's gainer bars moved to a shared `GainBars` helper, which `package show` also uses for versions.

### Slice 8 - Export and packaging

- [x] CSV and JSON export, with ISO dates and culture-independent numbers (`snapshot export`, `--versions`, `--from`/`--to`, `--force`)
- [x] Read the version from the assembly instead of `Globals.AppVersion`
- [x] README (`src/D20Tek.NuGet.Portfolio/README.md`) and changelog entry (under v1.1.15)
- [x] Package as a dotnet tool (decision D2). Publishing happens with the next release tag

**Done when:** exported files open correctly, and the tool installs with `dotnet tool install`.

Verified with a local pack (`1.1.15-local`) installed by `dotnet tool install --tool-path`: `--version`, `package
import`, `snapshot add --all --quiet`, `dash`, and `snapshot export` all worked against a new database. The package
is about 20 MB because it carries SQLite native libraries for every platform.

### Slice 9 - Schedule commands

- [x] `schedule install [--time HH:mm]`, `schedule status`, and `schedule remove` (section 5)
- [x] Windows: a Task Scheduler task, registered with `schtasks.exe`
- [x] Linux: a `systemd` user timer and service
- [x] macOS: no automatic install; `schedule install` prints the `crontab` line to add by hand
- [x] Platform-specific code behind one interface, so the commands are tested with a fake scheduler
- [x] README section for each platform
- [x] The installed Windows task saves snapshots on two days in a row

**Done when:** on Windows, `schedule install` creates a task that has saved snapshots on two days in a row
with nobody running nu-port, `schedule status` reports its last and next run, and `schedule remove` deletes
it. The Linux unit files are checked on a Linux machine or in WSL.

**Notes:** `ISnapshotScheduler` has `WindowsTaskScheduler`, `SystemdScheduler`, and `CronScheduler`; external
commands go through `IProcessRunner`, and only the real `ProcessRunner` is excluded from coverage.
- Windows: the task runs `conhost.exe --headless <nu-port>` (decision D5), so no window opens. Its XML has no
  declaration, because `schtasks /Create /XML` rejects one that names UTF-8. Status reads `schtasks /Query /XML`,
  which is the same in every Windows language, and works out the next run from the saved time.
- `schedule status` shows the last 5 `SnapshotRuns`, so failures show the same way on every platform.
- Linux: WSL here has only the `docker-desktop` distribution, so the units were checked in a Debian container
  instead: `systemd-analyze --user verify` passes on systemd 257, and `systemd-analyze calendar` accepts the
  timer. A timer firing under a live user session has not been tested.
- Install, status, and remove were run against the real Task Scheduler before the tests were written.
- The task saved all 52 packages on its own on 2026-12-25, 26, and 27, but at 04:10 instead of 12:10. On this
  machine (Windows build 26300), Task Scheduler reads a start time without an offset as UTC, even one made with
  `schtasks /SC DAILY /ST`. The task XML now writes the local offset (`2026-12-27T12:10:00-08:00`), which Task
  Scheduler stores as UTC, and status shows that UTC time as today's local clock time. A task with an offset
  keeps the same UTC time all year, so its clock time moves an hour when daylight saving starts or ends. Every
  day still covers 24 hours, and `schedule install` moves it back. After reinstalling, the next run is 12:10.

## 5. Daily schedule

Users set up the daily snapshot with nu-port itself, so nobody needs a script (slice 9):

```
nu-port schedule install [--time 12:10]   # registers a daily "snapshot add --all --quiet"
nu-port schedule status                   # whether it is installed, plus the last and next run
nu-port schedule remove                   # unregisters it
```

- **Opt-in and visible.** Only `install` changes the machine. It prints exactly what it registered, and
  `remove` undoes it.
- **The scheduled command** is the path of the running `nu-port` (`Environment.ProcessPath`), so it works for
  an installed dotnet tool (`~/.dotnet/tools/nu-port`). `install` warns when run from a build folder, such as
  under `dotnet run`, because that path changes.
- **The default time** is 12:10 local time. The run uses the user's own account and default database.

| Platform | Mechanism | Notes |
|---|---|---|
| Windows | Task Scheduler task "nu-port daily snapshot" | Runs a missed start when the machine wakes, runs on battery, and needs a network |
| Linux | `systemd` user timer and service in `~/.config/systemd/user` | `Persistent=true` runs a missed start after boot |
| macOS | Printed `crontab` line only | cron skips runs while the Mac is asleep |

If the machine stays off all day, that day has no snapshot, and the delta rules handle the gap.

## 6. Decisions

| # | Question | Status |
|---|---|---|
| D1 | Save downloads per version? | Recommended yes, from slice 3. The data is already in the response, and past days can't be recovered later |
| D2 | Publish to nuget.org, or keep it for local use? | **Decided: publish to nuget.org.** In slice 8, set `IsPackable` and `PackAsTool` to `true`, so the next release tag publishes it with the other tools. The `nu-port` package id was free on 2026-12-23 |
| D3 | Track the old packages too, such as `D20Tek.Common`? | **Decided: not for now.** A separate "Legacy" collection can be added later if needed, with no code changes |
| D4 | Run on the laptop, or in the cloud? | Laptop first. Consider a scheduled GitHub Action only if gaps become a problem, because the database would then need shared storage |
| D5 | Should the Windows task open a console window? | **Decided: no.** It runs through `conhost.exe --headless` (Windows 10 1809 and later; works but isn't documented). The S4U logon type would also hide it but can need admin rights |

**Still to check:** when nuget.org refreshes its download counts each day. If the counts often look
unchanged at 12:10, move the run later.

## 7. Mapping from `remaining-tasks.md`

| Task | Covered by |
|---|---|
| 0. Upgrade to .NET 10 | Already done |
| 1. Complete the week command | Slice 5 |
| 2. Month command | Slice 5 |
| 3. Year command | Slice 5 |
| 4. `DownloadsHelper` tests | Slice 1 |
| 5. `DownloadsTableBuilder` tests | Slice 1 |
| 6. Table rendering for date ranges | Slice 5 |
| 7. Trends and deltas | Slices 4 and 5 |
| 8. CSV and JSON export | Slice 8 |
| 9. Date range query tests | Slice 5 |
| 10. Dashboard | Slice 6 |

## 8. References

- [NuGet search API](https://learn.microsoft.com/en-us/nuget/api/search-query-service-resource)
- [nuget.org profile for DarthPedro](https://www.nuget.org/profiles/DarthPedro)
- [Spectre.Console BarChart](https://spectreconsole.net/console/widgets/bar-chart/)
