# Changelog

All notable changes to this project are documented in this file.

## Release v1.1.17 (2027-01-01)

### Fixed

- `nu-port` now reads download counts from the freshest nuget.org search region. nuget.org runs search in two
  regions, and the primary region's counts can stop updating for days (they froze from 2026-12-30 to 2027-01-01)
  while the other region keeps up. nu-port checks when each region last updated its counts and queries the newest
  one, falling back to the primary region when it can't tell. This applies to `snapshot add`, `get-current`, and
  `package import`. The regions are checked in parallel, and a region that doesn't answer within 10 seconds is
  skipped, so a slow region adds at most a few seconds to a run instead of holding it up.

### Added

- `nu-port snapshot add` and `get-current` show when nuget.org last updated the counts and warn when that's more
  than a day old, or, when nuget.org doesn't say, when no package changed since the last snapshot. Each snapshot
  run records that time and a stale flag, and `schedule status` shows them in a new `nuget.org data` column.

## Release v1.1.16 (2026-12-30)

### Added

- `nu-port package versions` (`p v`) lists every version of a package with its total and its daily, weekly, and
  monthly gains, so you can see how quickly a new release is being picked up. It shows the top 20 versions by
  weekly gain; `--top 0` lists them all, and `--sort day|week|month|total|version` changes the order (`version`
  lists newest first).

### Changed

- `nu-port dashboard` now lists the top 20 packages by default, up from 15, to match `package versions`.

## v1.1.15 (2026-12-27)

### Added

- New `nu-port` tool (NuGet Portfolio), published to nuget.org for the first time. It tracks the download history
  of your NuGet packages: `package import --owner` tracks all of an owner's packages, `snapshot add --all` saves a
  daily snapshot of totals and downloads by version, and `dash`, `snapshot week|month|year`, and `package show`
  report gains, change against the previous period, trends, and downloads by version. `schedule install` sets up
  the daily snapshot (Windows Task Scheduler, a systemd user timer, or a printed crontab line on macOS), and
  `snapshot export` writes the history to CSV or JSON. Download counts come from the nuget.org search API, which
  can trail the package page on nuget.org by a few hours.

### Changed

- Updated Microsoft Entity Framework Core and Extensions packages from 10.0.15 to 10.0.16.

### Security

- Audited resolved dependencies for known vulnerabilities. No vulnerable packages were reported, and `Microsoft.Extensions.Validation` was not present in the resolved project graphs.
