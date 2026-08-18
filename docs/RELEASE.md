# V1 Release publish contract

## Publish command

Run from the repository root on a Windows machine with the .NET 10 SDK:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Publish-RunCatDashboard.ps1
```

The script owns cleaning, publishing, contamination validation and zip creation.
It does not accept configuration or runtime arguments, so the V1 contract stays
fixed and reproducible.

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

The package contains the application and the Windows runtime files produced by
`dotnet publish`. It does not contain repository source, tests, development
metadata or user data.

## Staging and data isolation

The script removes and recreates only the explicit repository-local
`artifacts/release/win-x64/` directory and its sibling zip artifact. Both paths
are inside the repository and ignored by `.gitignore`.

Application data remains outside the package:

- Settings: `%LocalAppData%\RunCatDashboard\settings.json`
- Logs: `%LocalAppData%\RunCatDashboard\Logs`
- Custom animations: `%LocalAppData%\RunCatDashboard\Animations`

The package does not copy those locations or any existing repository-local
developer data.

## Contamination validation

Before creating the zip, the script rejects staging files containing settings,
logs, custom animations, tests, test results, `bin`, `obj`, `.tokensave`, Git or
worktree metadata, repository documentation, source files, scripts, and stale
Issue/worktree names. It requires `RunCatDashboard.exe` to exist.

After creating the zip, it applies the same checks to every archive file entry.
The command fails when any validation rule is violated.

## Known package assumptions

- The package targets Windows x64 and does not support Linux, macOS or ARM64.
- V1 provides a folder and zip artifact, not an MSI, MSIX, Store package or
  installer.
- V1 does not include signing infrastructure or automatic updates.
- The publisher still requires the .NET 10 SDK. Package users only need to
  extract the folder or zip and run `RunCatDashboard.exe` on supported Windows.
