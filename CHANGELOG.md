# Changelog

All notable changes to this project are documented in this file.

## Release v1.1.16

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
