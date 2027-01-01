# Announcing nu-port: track how your NuGet packages are doing

If you publish packages on nuget.org, you have probably asked yourself questions like these:

- How many downloads did my packages get this week?
- Is that new package picking up, or did it stall?
- Which version are people still using?

nuget.org can't really answer them. It shows each package's total downloads for today, and that's it. There is no
history, so you can't see how much a package grew yesterday, last week, or last month unless you wrote the numbers
down yourself.

That's why I built **nu-port** (short for "NuGet Portfolio"), a free .NET command-line tool that writes those numbers down for you. Once a day it
saves a snapshot of the download counts for every package you track. Then it shows you how your downloads are
changing: daily and weekly gains, trends, your top gainers, and downloads by version.

Everything nu-port saves stays on your machine, in a small local SQLite database. Your history is just one file
that you can back up, copy, or open with any SQLite tool.

## Install it

nu-port is a .NET tool, so you install it with the .NET CLI:

```bash
dotnet tool install --global nu-port
```

To update it later:

```bash
dotnet tool update --global nu-port
```

It runs on Windows, Linux, and macOS. There's no account to create and no service to sign up for.

## Step 1: Pick the packages to track

The quickest way to start is to track every package you own. Give nu-port your nuget.org user name:

```bash
nu-port package import --owner <your nuget.org name>
```

nu-port looks up all of that owner's packages on nuget.org and starts tracking them. If you run it again after you
publish a new package, it adds the new one and skips the ones it already tracks. You can also run it with a
different owner, such as an organization you publish under.

If you only care about a few packages, add them one at a time:

```bash
nu-port package add --package-id <package id>
```

### Collections

A collection is a named list of packages, like a playlist. You might have one for your Blazor components and one
for your command-line tools. A package can be in as many collections as you like, and its history is shared, so
it's never counted twice. Collections are optional. Everything works across all of your packages without them.

nu-port starts with one collection, called "Default", with id 1. To make more:

```bash
nu-port collection add --name "Blazor"                           # create a collection (this one gets id 2)
nu-port collection add-package --id 2 --package-id <package id>  # put a package in it
nu-port collection list                                          # see your collections and their ids
```

You can also fill a collection as you import, by adding `--collection-id <id>` to `package import`. Most commands
take `-c <id>` to look at one collection, or `--all` for everything you track.

## Step 2: Save your first snapshot

```bash
nu-port snapshot add --all
```

This reads the current download counts from nuget.org and saves them, along with the downloads for each version.
If you run it again on the same day, it updates that day instead of adding a second one.

## Step 3: Let it run every day

nu-port only knows what it has saved. A day without a snapshot can't be filled in later, because nuget.org doesn't
keep the history either. So the most important step is to run the snapshot every day, at about the same time, so
each daily gain covers the same span.

You don't have to remember to do this. nu-port sets it up for you:

```bash
nu-port schedule install
```

That's it. By default it runs every day at 12:10 local time. To pick another time, use the 24-hour clock:

```bash
nu-port schedule install --time 18:30
```

Running it again just changes the time. What it sets up depends on your system:

- **Windows:** a Task Scheduler task called "nu-port daily snapshot". It runs without opening a window, runs on
  battery, waits for a network connection, and catches up if your PC was asleep at the scheduled time.
- **Linux:** a systemd user timer. If the machine was off, the missed run happens after the next boot. User timers
  only run while you're logged in, unless you turn on `loginctl enable-linger`.
- **macOS:** nu-port prints a line for you to add with `crontab -e`. It never edits your crontab itself. Keep in
  mind that cron skips runs while the Mac is asleep.

A couple of tips:

- Install nu-port as a global tool before you schedule it, because the schedule runs the installed copy.
- Run the schedule on one machine only. Each machine keeps its own database, so two schedules would build two
  separate histories. If you move to a new machine, copy the `nu-port.db` file over. You'll find it here:
  - Windows: `%LOCALAPPDATA%\d20Tek\nu-port\nu-port.db`
  - Linux: `~/.local/share/d20Tek/nu-port/nu-port.db`
  - macOS: `~/Library/Application Support/d20Tek/nu-port/nu-port.db`

  To keep it somewhere else, set the `NU_PORT_DB` environment variable to the file's path before you run
  `schedule install`, so the scheduled run uses the same file. On Windows, set it as a user variable
  (`setx NU_PORT_DB <path>`) so the scheduled task can see it.

To check that it's working, or to remove it:

```bash
nu-port schedule status    # whether it's installed, the next run, and the last 5 runs
nu-port schedule remove    # remove it
```

## The commands you'll use most

Once the schedule is running, you mostly just read the numbers. Here's what a typical routine looks like.

### Every day

```bash
nu-port dash
```

The dashboard is the main view. It shows your total downloads, today's and this week's gains, an 8-week trend for
each package, and your top gainers this week. Here's part of mine:

```
╭─────────────────────────────────────┬────────┬──────┬─────┬──────────╮
│ Package                             │  Total │  +1d │ +7d │ 8 weeks  │
├─────────────────────────────────────┼────────┼──────┼─────┼──────────┤
│ create-guid                         │  8,726 │  +15 │   - │ ········ │
│ d20tek-dicenotation                 │ 11,772 │  +29 │   - │ ········ │
│ D20Tek.BlazorComponent.Core         │ 14,392 │ +214 │   - │ ········ │
│ D20Tek.BlazorComponents.Spinner     │ 12,208 │  +76 │   - │ ········ │
╰─────────────────────────────────────┴────────┴──────┴─────┴──────────╯
```

(This was taken a few days after I started tracking, which is why the weekly numbers and trends are still empty.)

By default it lists your top 20 packages by this week's gain. You can change that:

```bash
nu-port dash --sort day           # biggest movers today
nu-port dash --sort change        # biggest change against last week
nu-port dash --sort name --top 0  # every package, A to Z
nu-port dash -c 2                 # just one collection
```

### When something catches your eye

```bash
nu-port package show -p <package id>
```

This shows one package in detail: its gains, a chart of daily downloads, and a chart of this week's top versions.

When you want the full picture of every version, use:

```bash
nu-port package versions -p <package id>
```

This lists each version with its total downloads and its gains for the last day, week, and month. It's the best way
to see whether people are moving to your latest release or sticking with an older one. It lists the 20 versions
with the biggest gain this week. Add `--top 0` to see them all, or `--sort version` to list them newest first.

### Once a week or once a month

```bash
nu-port snapshot week --all
nu-port snapshot month --all
nu-port snapshot year --all
```

These show each package's gain for the period, how it compares with the period before, and a small trend chart.

### Now and then

```bash
nu-port schedule status
```

Check this if the numbers ever look flat. It shows the last 5 runs, including any packages that failed.

### Short versions

Every command has a short alias, which is handy once you know your way around:

| Long form | Short form |
|---|---|
| `nu-port dashboard` | `nu-port dash` |
| `nu-port package show -p <id>` | `nu-port p s -p <id>` |
| `nu-port package versions -p <id>` | `nu-port p v -p <id>` |
| `nu-port snapshot week --all` | `nu-port s w --all` |
| `nu-port schedule status` | `nu-port sch st` |

## Reading the numbers

A few things to know when you look at the results:

- **Gains need history.** `+1d` shows up after your second daily snapshot, `+7d` after a week, and the comparison
  with the previous week after two weeks. Until then you'll see `-`.
- **`-` never means zero.** It means there isn't enough history yet.
- **`~` before a gain** means a day was missed, so the gain covers a little more than the period. In the version
  list it means version history started partway through the period, so the gain covers a little less.
- **Counts can lag behind nuget.org a bit.** nu-port reads the nuget.org search API, which sometimes trails the
  numbers on the package page by a few hours. Nothing is lost when that happens. The difference just shows up in the
  next day's gain. Once in a while nuget.org's counts stop updating for a day or more. nu-port reads from whichever
  nuget.org search region has the newest counts, and it warns you when even those are more than a day old.

## Take your data with you

Your history is yours. You can export it to CSV or JSON and open it in a spreadsheet or feed it to another tool:

```bash
nu-port snapshot export --all -o downloads.csv
nu-port snapshot export --all -o versions.json --versions
```

## Interactive mode

If you'd rather not retype `nu-port` each time, run it with no arguments. You get a prompt where you can run one
command after another, then type `exit` when you're done:

```
nu-port> dash
nu-port> package show -p d20tek-dicenotation
nu-port> exit
```

## Get started

Here's the whole setup in four commands:

```bash
dotnet tool install --global nu-port
nu-port package import --owner <your nuget.org name>
nu-port snapshot add --all
nu-port schedule install
```

Then check `nu-port dash` each day and watch your history build up. Every command has `--help` if you want to see
all of its options.

nu-port is open source and part of the [d20Tek cli-tools](https://github.com/d20Tek/cli-tools) collection. If you
find a bug or have an idea, open an issue there. I'd love to hear how you use it.
