# V1 Release publish contract

## Publish command

The documented release process uses `powershell.exe` from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Publish-RunCatDashboard.ps1
```

The script owns cleaning, publishing, contamination validation and zip creation.
It does not accept configuration or runtime arguments, so the V1 contract stays
fixed and reproducible. The script is compatible with the built-in Windows
PowerShell 5.1 and does not require PowerShell 7 or `pwsh`.

## Publisher and end-user prerequisites

The V1 package target is Windows x64. The publish script fixes the RID to
`win-x64`, but it does not enforce the publisher host architecture.

The currently verified publisher baseline is:

- A Windows x64 publisher host.
- The .NET 10 SDK.
- Windows PowerShell 5.1. PowerShell 7 may be installed, but the publish command
  intentionally uses `powershell.exe` and does not require `pwsh`.
- NuGet restore access, or a local package cache containing the required
  application packages and `win-x64` runtime packs.

Running the package requires Windows 10 or Windows 11 on x64. End users do not
need the .NET 10 SDK, the .NET Desktop Runtime, Visual Studio, the source
repository or any publishing command. They extract the ZIP and run
`RunCatDashboard.exe`.

## V1 package contract

| Property | Value |
|---|---|
| Configuration | `Release` |
| RuntimeIdentifier | `win-x64` |
| SelfContained | `true` |
| PublishTrimmed | `false` |
| PublishSingleFile | `false` |
| PublishReadyToRun | `false` |
| Publish format | Folder-based |
| Staging directory | `artifacts/release/win-x64/` |
| Zip artifact | `artifacts/release/RunCatDashboard-v1-win-x64.zip` |

V1 uses a self-contained `win-x64` folder publish so package users do not need
development tools or a separately installed .NET 10 Windows Desktop Runtime.
The tradeoff is a larger package and Windows x64-only support. Folder publish,
trimming disabled, single-file disabled and ReadyToRun disabled keep the first
release behaviour close to the tested application output.

The package contains the application and the self-contained .NET runtime and
Windows Desktop runtime files produced by `dotnet publish`. It does not contain
repository source, tests, development metadata or file-based user data.

## Staging and data isolation

The script removes and recreates only the explicit repository-local
`artifacts/release/win-x64/` directory and its sibling zip artifact. Both paths
are inside the repository and ignored by `.gitignore`.

File-based application data remains outside the package:

- Settings: `%LocalAppData%\RunCatDashboard\settings.json`
- Logs: `%LocalAppData%\RunCatDashboard\Logs`
- Custom animations: `%LocalAppData%\RunCatDashboard\Animations`

Enabling Windows login startup also creates or maintains the current user's
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value named
`RunCatDashboard`. Disabling the setting deletes and rechecks that value. This
Registry state is separate from both LocalAppData and the package directory.

The package does not copy the file-based data locations or any existing
repository-local developer data.

## Contamination validation

Before creating the zip, the script rejects staging files containing settings,
logs, custom animations, tests, test results, `bin`, `obj`, `.tokensave`, Git or
worktree metadata, repository documentation, source files, scripts, and stale
Issue/worktree names. It requires `RunCatDashboard.exe` to exist.

After creating the zip, it applies the same checks to every archive file entry.
The command fails when any validation rule is violated.

## Verified package baseline

The documented `powershell.exe` entry point has been manually verified through
publish, staging validation, ZIP creation and ZIP validation. A clean-machine
Windows Sandbox smoke test without the `dotnet` CLI or SDK also verified that:

- `RunCatDashboard.exe` launches directly from the extracted self-contained package.
- Settings persist across application restarts.
- PNG sprite-sheet import works, and the selected custom animation persists
  across application restarts.
- Settings, logs and custom animation files remain under
  `%LocalAppData%\RunCatDashboard`.
- The extracted release directory remains free of settings, logs and custom
  user animation files.

These checks validate the package and file-based user-data separation. They do
not cover the HKCU Run registration and do not complete all V1 release validation.

## Pending V1 release validation

The following items remain before the final V1 release:

- Host DPI, mixed-DPI, multi-monitor, negative-coordinate, fullscreen, Topmost
  and focus validation where applicable.
- Explorer restart, tray recovery, Close-to-Hide, hotkey conflict and repeated
  exit/relaunch checks.
- The 24-hour soak and CPU, memory, disk-write and resource stability review.
- Final Release build, full test and package generation/contamination verification
  from the intended release source revision.

## Known package assumptions

- The package targets Windows x64 and does not support Linux, macOS or ARM64.
- V1 provides a folder and zip artifact, not an MSI, MSIX, Store package or
  installer.
- V1 does not include signing infrastructure or automatic updates. The current
  ZIP is unsigned, so Windows may display an Unknown Publisher or Microsoft
  Defender SmartScreen warning.
