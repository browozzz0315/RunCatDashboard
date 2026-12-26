# Development workflow

## Open project

Run from the repository root:

```powershell
code .
```

## Restore and verify

```powershell
dotnet restore
dotnet build
dotnet test
```

## Run application

```powershell
dotnet run --project ".\src\RunCatDashboard.App"
```

## V1 Release publish

The V1 package target is Windows x64. The script fixes the publish RID to
`win-x64`, but it does not enforce the publisher host architecture. The currently
verified publisher baseline is Windows x64 with the .NET 10 SDK, Windows
PowerShell 5.1 and NuGet restore access or an equivalent local package cache.
The documented process intentionally uses `powershell.exe`; PowerShell 7 and
`pwsh` are not required.

Run the fixed Windows x64 self-contained folder publish from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Publish-RunCatDashboard.ps1
```

The command cleans `artifacts/release/win-x64/`, publishes the application,
validates the staging directory, creates
`artifacts/release/RunCatDashboard-v1-win-x64.zip`, and validates the archive.
The runtime strategy, publisher/end-user prerequisite distinction, verified
Windows Sandbox baseline and pending V1 release checks are documented in
[`RELEASE.md`](RELEASE.md). End users run `RunCatDashboard.exe` from the
extracted self-contained ZIP and do not need the .NET 10 SDK or Desktop Runtime.

Diagnostic files are written only to `%LocalAppData%\RunCatDashboard\Logs`.
Use `-- --log-level Trace` for one process, and add
`--enable-high-frequency-trace` only when polling diagnostics are explicitly
required. These switches are not persisted. See
[`DIAGNOSTIC_LOGGING.md`](DIAGNOSTIC_LOGGING.md) for rotation, retention,
privacy, failure handling, and manual verification.

## Native Codex session

Run from the repository root:

```powershell
codex
```

## Headroom-wrapped Codex session

Run from the repository root:

```powershell
headroom wrap codex
```

## Initial A/B measurement

Record task description, start and end time, whether Headroom was enabled, Codex model and reasoning level, Codex token usage, Headroom token savings, files changed, build and test results, and manual correction time.

Do not run the exact same implementation task twice against the same working tree. Use comparable tasks or separate Git branches for controlled comparisons.

## Definition of done

A V1 task is complete only when requested behavior is implemented, build succeeds, relevant tests pass, manual checks are listed, resource implications are considered, no unrelated changes are included, and a suitable commit message is provided.

## System tray and hotkey verification

The tray and global-hotkey unit tests use adapters and do not prove Windows
shell integration. Before release, follow the manual checklist in
[`SYSTEM_TRAY_AND_HOTKEYS.md`](SYSTEM_TRAY_AND_HOTKEYS.md), including an Explorer
restart, hotkey conflicts, Close-to-Hide, fullscreen visibility precedence, and
repeated exit/relaunch checks.

## Settings and startup verification

Settings tests use injectable file and Registry adapters and never modify the
real HKCU Run key. Before release, follow
[`SETTINGS_AND_STARTUP.md`](SETTINGS_AND_STARTUP.md): inspect current schema v6
under LocalAppData and migrations from versions 1 through 5, animation catalog
fallback, malformed/unsupported backups, hidden startup without Show/Hide
flicker, multi-monitor placement, runtime sampling changes, Settings Save/Cancel,
quoted executable reconciliation, and explicit shutdown flush. Debug output may
be locked by a running app; do not terminate a user process, and verify with
`dotnet build -c Release` plus `dotnet test -c Release` instead.

Overlay presentation changes also require manual verification of all four size
modes, field combinations, content-driven Height, small-work-area scrolling,
post-layout clamp, CatOnly Interactive controls and ClickThrough hotkey／tray
recovery. Unit tests do not prove WPF layout or DPI behavior.
