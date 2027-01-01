# nu-port
A command-line tool that tracks the download history of your NuGet packages. nuget.org shows only today's
total, so nu-port saves a daily snapshot of every package you track, then shows how downloads are changing:
daily and weekly gains, trends, top gainers, and downloads by version.

Run nu-port in your favorite console window.

## Features
- Track every package an owner has published on nuget.org with one command
- Group packages into collections; a package can be in any number of collections
- Save a daily snapshot of total downloads and downloads by version, on a schedule nu-port sets up for you
- Dashboard with portfolio totals, daily and weekly gains, 8-week trends, and top gainers
- Week, month, and year views with gains, change against the previous period, and sparklines
- Package detail with a daily gains chart and downloads by version
- Version table with each version's total and daily, weekly, and monthly gains, to see how a release is adopted
- Export the history to CSV or JSON
- Readable at 80 columns, with an ASCII fallback for terminals without Unicode
- Supports an interactive mode for multi-command sessions

## Installation
Install globally using the .NET CLI:

```bash
dotnet tool install --global nu-port
```

To update the tool:

```bash
dotnet tool update --global nu-port
```

## Quick start
```bash
nu-port package import --owner <your nuget.org name> --collection-id 1   # track all of your packages
nu-port snapshot add --all                                              # save today's counts
nu-port schedule install                                                # save them every day at 12:10
nu-port dash                                                            # see the portfolio
```

Gains need history: `+1d` appears after the second daily snapshot, `+7d` after a week, and `vs prev` after
two weeks (see [Daily snapshots](#daily-snapshots)).

## Usage
```
USAGE:
    nu-port [OPTIONS] [COMMAND]

OPTIONS:
    -h, --help       Prints help information
    -v, --version    Prints version information

COMMANDS:
    start          Starts an interactive prompt for managing your NuGet Portfolio
    dashboard      Shows the portfolio: totals, daily and weekly gains, trends, and top gainers (alias: dash)
    collection     Manages collections: named lists of tracked packages
    package        Manages tracked packages and shows one package in detail
    get-current    Gets current download counts from nuget.org without saving them
    snapshot       Saves, views, and exports daily download snapshots
    schedule       Installs, checks, or removes the daily snapshot schedule
```

Running `nu-port` with no arguments starts **interactive mode**, where you can run multiple commands in a
single session. Type `exit` to quit or `--help` to list available commands:

```
nu-port> dash
nu-port> package show -p d20tek-dicenotation
nu-port> exit
```

### Commands
| Command | Aliases | Purpose |
|---|---|---|
| `dashboard [-c <id>] [--top <n>] [--sort total\|day\|week\|change\|name] [-d <date>]` | `dash` | Portfolio dashboard. Shows every tracked package unless `-c` is given; lists the top 20 (`--top 0` for all). `--sort name` lists packages A to Z |
| `package import --owner <name> [--collection-id <id>]` | `p imp` | Track all of an owner's packages, skipping any already tracked |
| `package add --package-id <id> [--owner <name>] [--collection-id <id>]` | `p a`, `p +` | Track one package |
| `package list` / `edit` / `delete` | `p ls` / `p e` / `p d` | List, rename, or stop tracking packages. Deleting a package deletes its history |
| `package show (-p <nuget id> \| -i <id>) [--days <n>] [-d <date>]` | `p s` | One package in detail: gains, a daily gains chart, and downloads by version |
| `package versions (-p <nuget id> \| -i <id>) [--top <n>] [--sort day\|week\|month\|total\|version] [-d <date>]` | `p v` | Every version of one package with its total and `+1d`, `+7d`, and `+1mo` gains; lists the top 20 by weekly gain (`--top 0` for all). `--sort version` lists newest first |
| `collection list` / `add` / `edit` / `delete` | `c ls` / `c a` / `c e` / `c d` | Manage collections. Deleting a collection keeps its packages and their history |
| `collection add-package` / `remove-package --id <id> --package-id <nuget id>` | `c add-pkg` / `c rm-pkg` | Add or remove a package in a collection |
| `snapshot add (-c <id> \| --all) [--quiet]` | `s a`, `s +` | Save today's counts. Running it again on the same day updates that day |
| `snapshot week` / `month` / `year (-c <id> \| --all) [-d <date>]` | `s w` / `s m` / `s y` | Totals, gains, change, and trend for the period ending today or `--date` |
| `snapshot today -c <id>` / `snapshot delete -c <id> -d <date>` | `s t` / `s d` | List or delete one day's snapshots |
| `snapshot export (-c <id> \| --all) -o <file> [-f csv\|json] [--versions] [--from <date>] [--to <date>] [--force]` | `s x` | Export the history |
| `get-current for-id` / `for-coll` / `for-all` | `gc pid` / `gc cid` / `gc all` | Check current counts on nuget.org without saving them |
| `schedule install [--time HH:mm]` / `status` / `remove` | `sch i` / `sch st` / `sch rm` | Set up, check, or remove the daily snapshot (see [Daily snapshots](#daily-snapshots)) |

The aliases column shows the shortest form; longer ones also work: `coll` for `collection`, `pack` for `package`,
`snap` for `snapshot`, `get-curr` and `curr` for `get-current`, and `del`, `ed`, `remove-pkg`, and `coll` (for
`for-coll`) for the commands under them. Every command has `--help` with its options and examples. Dates can be
written as `2026-12-24`.

### Reading the numbers
- `~` before a gain means a day was missed, so the gain covers slightly more than the period.
- `-` means there isn't enough history yet. It never means zero.
- `vs prev` compares this period's gain with the one before: `▲ 41%` means 41% more downloads than last period.
- Sparklines and charts show gains, not totals, and missing days are drawn as `·`.
- Downloads by version start with your first snapshot; until a full week of version history exists, the view
  says when it started. In `package versions`, a `~` gain is counted from that start, so it covers less than
  the period, and the gains end on the package's latest snapshot.
- Counts come from the nuget.org search API, which can trail the package page on nuget.org by a few hours.
  The difference is never lost: it shows up in the next day's gain.
- nuget.org runs search in more than one region, and one region's counts sometimes stop updating for a day or
  more. nu-port checks when each region last updated its counts and reads from the freshest one.
  `snapshot add` and `get-current` show that time ("nuget.org download counts as of ...") and warn when it's more
  than a day old. When nuget.org doesn't say, they warn if no package changed since the last snapshot.

## Daily snapshots
nu-port only knows what it has saved, so it needs to run once a day, at about the same time each day so daily
gains cover the same span. Let nu-port set that up:

```bash
nu-port schedule install                # every day at 12:10 local time
nu-port schedule install --time 18:30   # or pick a time (24-hour clock); running it again changes the time
nu-port schedule status                 # whether it is installed, the next run, and the last 5 runs
nu-port schedule remove                 # remove it
```

The schedule runs `nu-port snapshot add --all --quiet` as you, using the installed tool's path, so install the
tool with `dotnet tool install --global nu-port` before scheduling it. `--quiet` prints nothing on success and
never prompts. It exits with `0` when every package was saved, `1` when some failed, and `-1` when nothing was
saved; `schedule status` shows each run's results, including failures, and when nuget.org last updated the
counts that run saved. A run marked `stale` or `no change` saved counts that nuget.org hadn't refreshed; the
missing downloads show up in a later run's gain.

Run the schedule on one machine only. Each machine keeps its own database, so two schedules would build two
separate histories.

| Platform | What `schedule install` does |
|---|---|
| Windows | Adds the Task Scheduler task "nu-port daily snapshot". It runs without opening a window, runs a missed start when the PC wakes, runs on battery, and waits for a network connection. The task keeps the same UTC time all year, so when daylight saving time starts or ends it runs an hour earlier or later by the clock; run `schedule install` again to move it back. |
| Linux | Adds the systemd user units `nu-port-snapshot.service` and `.timer` in `~/.config/systemd/user` and enables the timer. A missed start runs after the next boot. User timers only run while you're logged in unless you run `loginctl enable-linger`. |
| macOS | Prints a `crontab` line to add with `crontab -e`; nu-port doesn't edit your crontab. `schedule status` finds the line, and `schedule remove` tells you which line to delete. cron skips runs while the Mac is asleep. |

If you use `NU_PORT_DB`, set it before installing. On Linux and macOS, the schedule includes it. On Windows, the
task only sees it when it's a user environment variable (`setx NU_PORT_DB <path>`), and `schedule install` warns
when it isn't.

## Exporting
```bash
nu-port snapshot export --all -o downloads.csv
nu-port snapshot export -c 1 -o versions.json --versions --from 2026-12-01
```

The format comes from the file extension unless `--format` is given. Package exports have one row per package
per day (`packageId,date,downloads`); `--versions` exports downloads by version instead
(`packageId,version,date,downloads`), with a row only on days a version's count changed. Dates are `yyyy-MM-dd`
and numbers have no thousands separators in every locale. An existing file is only replaced with `--force`.

## Where the data lives
nu-port keeps its history in a SQLite database at:

- Windows: `%LOCALAPPDATA%\d20Tek\nu-port\nu-port.db`
- Linux: `~/.local/share/d20Tek/nu-port/nu-port.db`
- macOS: `~/Library/Application Support/d20Tek/nu-port/nu-port.db`

Set the `NU_PORT_DB` environment variable to use a different file. The database is created and upgraded
automatically.
