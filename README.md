# Ezer Digitals

Shop management and billing system for the Ezer Digitals electronics shop: technician jobs, billing
and customer management. Windows desktop application built with WPF on .NET 10.

## Requirements

- Windows 10 or 11
- .NET 10 SDK (10.0.100 or later; `global.json` rolls forward to the newest installed 10.0.x feature band)
- Visual Studio 2026 (the .NET 10 SDK needs MSBuild 18), or the `dotnet` CLI

Shop PCs that only run the app need nothing extra: the installer contains its own .NET runtime.

## Build, run and test

```powershell
dotnet tool restore                       # installs the pinned dotnet-ef tool
dotnet build EzerDigitals.sln
dotnet run --project src/EzerDigitals.App
dotnet test --solution EzerDigitals.sln   # uses Microsoft.Testing.Platform (see global.json)
```

## Building the installer

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
```

This runs the tests and publishes a self-contained, ReadyToRun win-x64 build. It then builds
`artifacts\installer\EzerDigitals-Setup.exe` (plus the `EzerDigitals.msi` inside it).

- The installer is built with **WiX Toolset 5.0.2**, which is downloaded automatically as an MSBuild SDK.
  Nothing needs to be installed. WiX 6+ is deliberately not used because of its Open Source
  Maintenance Fee terms.
- It installs for all users into `Program Files\Ezer Digitals`, with Start-menu and desktop shortcuts.
  Installing needs administrator approval once.
- To release an update, increase `<Version>` in `Directory.Build.props` and rebuild. Running the new
  Setup.exe upgrades in place.
- Install, upgrade and uninstall never touch shop data in `%LocalAppData%\EzerDigitals`.
- Never change the `UpgradeCode` values in `Package.wxs` and `Bundle.wxs`. Windows uses them to
  recognise earlier versions.
- `installer\EzerDigitals.Setup\License.rtf` is the text on the first page of the setup wizard.
  Replace it with your own terms if needed.
- `installer\tools\New-AppIcon.ps1` regenerates the application icon.

## Documentation

- [`docs/`](docs/README.md): shop owner documents (release notes, user guide, installation and
  backup, third-party licences) and developer documents (project guide, release process).
- Build PDFs of them with `powershell -ExecutionPolicy Bypass -File docs\tools\build-pdfs.ps1`. The
  output goes to `artifacts\docs\`.
- [`CHANGELOG.md`](CHANGELOG.md) is the version history.
- [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt) and `licenses/` hold the open-source notices.
  They are copied next to `EzerDigitals.exe` and installed with the app.

## Solution layout

```
src/
  EzerDigitals.Core            Entities, enums, service contracts, DTOs, validation, exceptions. No app-project references.
  EzerDigitals.Infrastructure  EF Core + SQLite persistence, repositories, exports, Serilog setup. → Core
  EzerDigitals.Presentation    WPF views, view models (CommunityToolkit.Mvvm), styles, navigation. → Core
  EzerDigitals.App             Composition root: generic host, DI, configuration, startup, main window. → all three
tests/
  EzerDigitals.Core.Tests            → Core
  EzerDigitals.Infrastructure.Tests  → Core, Infrastructure (temporary SQLite databases only)
```

Dependency rules:

- Core references no other application project.
- Presentation never references Infrastructure.
- View models talk to application services, never to `DbContext`.
- All wiring happens in `EzerDigitals.App/DependencyInjection/AppHostFactory.cs`.
- Package versions are pinned once, in `Directory.Packages.props` (central package management).
- Shared compiler settings live in `Directory.Build.props`. Nullable warnings are treated as errors.

## Where data is stored

Everything lives under `%LocalAppData%\EzerDigitals\`, never in the installation directory:

| Path | Contents |
|---|---|
| `ezer-digitals.db` (+ `-wal`, `-shm`) | SQLite database, the source of truth |
| `Logs\ezer-digitals-YYYYMMDD.log` | Daily rolling Serilog logs (31 days kept by default) |
| `Backups\` | Automatic backup taken before a schema migration is applied to an existing database |

To use a separate data folder (for training or testing, so the shop's real data is never touched),
set the `EZERDIGITALS_DATA_DIR` environment variable to a folder path before starting the app.

The database runs in WAL mode. To back it up manually, close the application and copy the
`ezer-digitals.db*` files together.

## Database migrations

On startup, the app creates the database if it is missing and applies any pending migrations. It never
drops or recreates an existing database. Before migrating an existing database, it writes a backup to
`Backups\`.

Create a migration after changing entities or configurations:

```powershell
dotnet ef migrations add <Name> `
  --project src/EzerDigitals.Infrastructure `
  --startup-project src/EzerDigitals.Infrastructure `
  --output-dir Persistence/Migrations
```

`DesignTimeDbContextFactory` lets the tooling run without starting the WPF app.

## Configuration

`src/EzerDigitals.App/appsettings.json` holds the log levels (`Serilog:MinimumLevel`) and log
retention (`Logs:RetainedFileCount`).

## Development status

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution foundation, DI, SQLite infrastructure, application shell | Done |
| 2 | Technician job management | Done |
| 3 | Dashboard | Done |
| 4 | Billing (drafts, generated GST bills, A4 print/PDF) | Done |
| 4b | Payments (part / full, cash, UPI, card, bank transfer; remove to correct mistakes) | Done |
| 5 | Customer management (list, search, add, edit) | Done |
| 6 | CSV export (jobs, invoices, payments, customers), installer | Done |

CSV files are UTF-8 with a byte-order mark so ₹ and names open correctly in Excel. Amounts are written
as plain numbers so they can be totalled. Text starting with `= + - @` is prefixed with an apostrophe
so a cell can never be run as an Excel formula.
