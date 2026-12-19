# Ezer Digitals: Developer Project Guide

This guide explains how Ezer Digitals is built and why. Read it before changing the code. It goes
from the big picture down to individual mechanisms, and ends with step-by-step recipes for common
changes.

| | |
|---|---|
| Version described | 1.0.0 (29 November 2026) |
| Stack | C# / .NET 10, WPF, MVVM (CommunityToolkit.Mvvm), EF Core 10 + SQLite, Serilog, WiX 5 |
| Size | 4 application projects, 2 test projects, 131 automated tests |

**Contents**
1. [What the system does](#1-what-the-system-does)
2. [Technology choices](#2-technology-choices)
3. [Solution structure and layering](#3-solution-structure-and-layering)
4. [One request end to end: "Generate Bill"](#4-one-request-end-to-end-generate-bill)
5. [Start-up and shutdown](#5-start-up-and-shutdown)
6. [Core layer](#6-core-layer)
7. [Infrastructure layer](#7-infrastructure-layer)
8. [Presentation layer](#8-presentation-layer)
9. [App layer: the composition root](#9-app-layer-the-composition-root)
10. [Money, GST and Indian formatting](#10-money-gst-and-indian-formatting)
11. [Error handling and logging](#11-error-handling-and-logging)
12. [Testing](#12-testing)
13. [Build, installer and release](#13-build-installer-and-release)
14. [Recipes for common changes](#14-recipes-for-common-changes)
15. [Pitfalls already hit](#15-pitfalls-already-hit)
16. [Known gaps and recommended next work](#16-known-gaps-and-recommended-next-work)
17. [Glossary](#17-glossary)

---

## 1. What the system does

Ezer Digitals is a **single-PC, offline desktop application** for an electronics repair shop. It
covers the whole life of a repair:

```
Customer brings device ─► Technician Job ─► parts & status updates ─► Ready
                                                                     │
           Paid ◄── Payments ◄── Generated Invoice ◄── Draft Invoice ◄┘
```

The modules (left-menu pages) are **Dashboard**, **Technician Jobs**, **Billing** (drafts, generated
invoices, payments, printing), **Customers** and **Settings**. Every list exports to **CSV**.

---

## 2. Technology choices

| Concern | Choice | Why |
|---|---|---|
| UI | WPF on .NET 10 (`net10.0-windows`) | Mature Windows desktop UI, strong data binding, printing via FlowDocument |
| UI pattern | MVVM with CommunityToolkit.Mvvm 8.4 | Source-generated `[ObservableProperty]` / `[RelayCommand]`, no reflection, testable view models |
| Database | SQLite via EF Core 10 | Zero-install, single file, easy backup, ample for one shop |
| DI / config / hosting | Microsoft.Extensions.Hosting (Generic Host) | Same composition model as ASP.NET Core, with validated DI |
| Logging | Serilog with a rolling file sink | Structured logs on disk with daily rolling and retention |
| Tests | xUnit v3 on Microsoft.Testing.Platform | xUnit v2 does not run on .NET 10 MTP; v3 is the supported line |
| Installer | WiX Toolset **5.0.2** (MSI + Burn bundle) | Industry-standard MSI. v5 avoids the OSMF fee introduced in v6. |
| Package versions | Central Package Management (`Directory.Packages.props`) | One place to pin every version. EF/Extensions are pinned to the **10.0.x** line on purpose. |

Build-wide settings are in `Directory.Build.props`:
- nullable reference types are on, and nullable warnings are **errors**;
- `AnalysisLevel=latest-recommended`;
- deterministic builds;
- `Version` = 1.0.0, the single source of the product version.

---

## 3. Solution structure and layering

```
src/
  EzerDigitals.Core            ← business: entities, rules, services, DTOs, repository interfaces
  EzerDigitals.Infrastructure  ← EF Core/SQLite, repositories, CSV export, Serilog setup
  EzerDigitals.Presentation    ← WPF views, view models, styles, printing, dialogs
  EzerDigitals.App             ← EzerDigitals.exe: host, DI wiring, startup, MainWindow
tests/
  EzerDigitals.Core.Tests             ← pure unit tests (no database)
  EzerDigitals.Infrastructure.Tests   ← service + repository tests against real temporary SQLite files
installer/
  EzerDigitals.Setup.Msi       ← WiX MSI package (Package.wxs)
  EzerDigitals.Setup           ← WiX Burn bundle → EzerDigitals-Setup.exe (Bundle.wxs)
  build-installer.ps1          ← test → publish → build installer
docs/                          ← owner documents and this guide
licenses/, THIRD-PARTY-NOTICES.txt  ← open-source notices shipped with the app
```

### Dependency rule

```
                 ┌──────────────────────┐
                 │   EzerDigitals.App    │  composition root (knows everything)
                 └──┬─────────┬───────┬──┘
                    │         │       │
        ┌───────────▼──┐  ┌───▼────────────────┐
        │ Presentation │  │  Infrastructure    │
        └───────────┬──┘  └───┬────────────────┘
                    │         │
                 ┌──▼─────────▼──┐
                 │     Core       │  references no other project
                 └────────────────┘
```

- **Core** has no dependency on WPF, EF Core or Serilog. It only uses `Microsoft.Extensions.Logging.Abstractions`.
- **Presentation never references Infrastructure.** View models call Core services. They never touch `DbContext`.
- **Infrastructure** implements the interfaces Core declares (`IUnitOfWorkFactory`, `IExportService`).
- Only **App** wires concrete types together, in `AppHostFactory.cs`.

This lets the business rules be tested without a UI. It also means the storage could be swapped
without touching the screens.

---

## 4. One request end to end: "Generate Bill"

Following one button click through every layer is the quickest way to understand the code.

```
JobBillingWindow.xaml        Button Command="{Binding GenerateBillCommand}"
        │  (no code-behind logic)
        ▼
JobBillingViewModel          [RelayCommand] GenerateBillAsync()
        │  - asks IDialogService to confirm ("this is final")
        │  - builds SaveInvoiceRequest (DTO) from the bound properties
        ▼
BillingService (Core)        GenerateAsync(request) → SaveAsync(request, issue: true)
        │  1. unitOfWorkFactory.Create()          – fresh DbContext
        │  2. BeginTransactionAsync()             – SQLite write lock (IMMEDIATE)
        │  3. load job; InvoiceValidator.Validate  – throws ValidationException
        │  4. reject if already Issued             – throws BusinessRuleException
        │  5. Apply(): copy job parts + fees → InvoiceLines; InvoiceCalculator.Calculate
        │  6. Sequences.NextValueAsync("Invoice/2026-27") → INV/2026-27/0004
        │  7. Status = Issued, PaymentStatus = Unpaid
        │  8. SaveChangesAsync + CommitAsync       – all or nothing
        ▼
UnitOfWork / InvoiceRepository / NumberSequenceRepository (Infrastructure) → EF Core → ezer-digitals.db
        │
        ▼ result DTO (InvoiceSaveResult)
JobBillingViewModel          reloads the sheet; IsIssued=true → UI switches to the Payments panel
```

If anything throws, the transaction is disposed without a commit, so it rolls back. The view
model catches:
- `ValidationException` → errors appear against the matching input fields (INotifyDataErrorInfo);
- `BusinessRuleException` → a message box with the rule's friendly text;
- anything else → logged, plus a generic "something went wrong" message.

Every other feature follows the same pattern:
**View → ViewModel command → Core service → UnitOfWork + repositories → SQLite.**

---

## 5. Start-up and shutdown

`src/EzerDigitals.App/App.xaml.cs`, `OnStartup`:

1. `ConfigureIndianFormatting()` sets the en-IN culture for the thread and for WPF bindings. See
   [section 10](#10-money-gst-and-indian-formatting).
2. A single-instance mutex (`Local\EzerDigitals.SingleInstance`) stops a second copy from running.
3. It resolves `ApplicationPaths`: `%LocalAppData%\EzerDigitals`, or the folder in the
   **`EZERDIGITALS_DATA_DIR`** environment variable. Use that variable for testing and training so
   the real database is never touched.
4. `AppHostFactory.Create()` builds the Generic Host (configuration, Serilog, DI). Missing or
   mis-scoped registrations fail here (`ValidateOnBuild`, `ValidateScopes`).
5. `GlobalExceptionHandler.Register()` hooks the dispatcher, AppDomain and unobserved-task exceptions.
6. `DatabaseInitializer.InitializeAsync()`:
   - creates the database if it is missing;
   - if migrations are pending on an existing database, **backs it up first** to
     `Backups\ezer-digitals-yyyyMMdd-HHmmss-pre-migration.db` using SQLite's online backup API;
   - applies the migrations and sets `journal_mode=WAL`;
   - never drops or recreates the database.
7. It shows `MainWindow`, and `MainWindowViewModel.Initialize()` navigates to the Dashboard.

If start-up fails, it logs the error, shows a friendly message naming the data folder, and exits
with code 1.

`OnExit` stops and disposes the host, which flushes the Serilog file, then releases the mutex.

---

## 6. Core layer

`src/EzerDigitals.Core`: plain C#, the heart of the system.

### 6.1 Data model

```
Customer 1 ──── * TechnicianJob 1 ──── * JobPart
    │                  │
    │                  └── 0..1 Invoice 1 ──── * InvoiceLine   (Part lines + Fee lines)
    └──────────── * Invoice          └──── * Payment

ShopSettings   (single row: shop name, address, GSTIN, default GST rate, footer)
NumberSequence (Name → NextValue; e.g. "Job", "Customer", "Invoice/2026-27")
```

| Entity | Key fields and rules |
|---|---|
| `Customer` | `CustomerCode` (CUS-00001, unique), `MobileNumber` (10 digits, **unique**, the identity used to match jobs to customers), optional `AlternateMobileNumber`, `Address` |
| `TechnicianJob` | `JobNumber` (JOB-00001, unique), `Status` (`JobStatus`, stored as a string), device fields, `ProblemReported` (required), `ServiceNotes`, `Parts` |
| `JobPart` | `PartCode?`, `PartName`, `Quantity` (1 to 10,000), `UnitPrice` (0 to ₹1 crore) |
| `Invoice` | At most **one per job** (unique `TechnicianJobId`). `Status` is Draft or Issued. `InvoiceNumber` is set only when issued. Stored totals. `AmountPaid`, `PaymentStatus`. `BalanceDue` is computed and not stored. |
| `InvoiceLine` | A **snapshot** of the job's parts (`LineType=Part`) plus extra fees (`LineType=Fee`) at billing time |
| `Payment` | `Amount`, `PaymentMethod`, `PaymentDate`, `ReferenceNumber?` |

Two deliberate design points:
- **Nothing is ever deleted.** There is no delete use case. A job is set to *Cancelled* instead.
  Foreign keys use `Restrict`, except for owned children (parts, lines, payments), which cascade.
- **Invoice lines are copied, not referenced.** Editing a job's parts after a bill is generated does
  not change the bill, which is what an accounting record should do.

Field lengths are centralised in `Entities/FieldLengths.cs`. The EF configuration and the validators
both read them.

### 6.2 Enums and workflow

`JobStatus` has ten values: New, Diagnosing, InProgress, WaitingForParts, WaitingForApproval, Ready,
Completed, Halted, Cancelled, Closed. `JobStatusExtensions` groups them:

| Group | Statuses | Used for |
|---|---|---|
| `Billable` | Ready, Completed, Closed | The "Awaiting Billing" list |
| `Pending` | New … WaitingForApproval, Halted | Dashboard "Pending" card |
| `Finished` | Completed, Closed | Dashboard "Completed" card |

Any status can move to any other. The workflow is guidance for staff, not enforced by the code.

`InvoiceStatus` is Draft or Issued. `PaymentStatus` is Unpaid, PartiallyPaid or Paid.
`PaymentMethod` is Cash, Upi, Card, BankTransfer or Other.

### 6.3 Services: the use cases

Every service is **stateless** and registered as a singleton. Each method opens its own short-lived
unit of work:

```csharp
await using var unitOfWork = unitOfWorkFactory.Create();
await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
// ... read, validate, change ...
await unitOfWork.SaveChangesAsync(ct);
await transaction.CommitAsync(ct);
```

| Service | Responsibilities |
|---|---|
| `TechnicianJobService` | Search jobs; load one; **SaveJobAsync** finds or creates the customer by mobile number (updating their name and address), assigns JOB-n for new jobs, and adds, updates or removes parts, all in one transaction |
| `BillingService` | Invoice list; "awaiting billing" list; the billing sheet; **SaveDraftAsync** and **GenerateAsync** (see section 4); **CreatePreviewAsync** builds a printable document from unsaved values; **GetInvoiceDocumentAsync** |
| `PaymentService` | **RecordPaymentAsync** (only on issued, not-fully-paid invoices, and never more than the balance due), **RemovePaymentAsync**, **GetPaymentsAsync**. `UpdatePaymentStatus` recalculates `AmountPaid` and `PaymentStatus` from the payment rows, so the stored totals can never drift. |
| `CustomerService` | Search, load, find by mobile, **SaveAsync** (create or edit). A duplicate mobile number gives a `ValidationException` that names the customer who already has it. |
| `DashboardService` | One `DashboardSummary`: counts by status, recent jobs, awaiting billing, drafts, today's and this month's revenue, unpaid count and outstanding amount |
| `ShopSettingsService` | Read and save the shop profile printed on invoices |
| `InvoiceCalculator` (static) | **The only place bill arithmetic happens.** See section 10. |
| `AmountInWords` (static) | "Rupees One Lakh Twenty Five Thousand … Only" in Indian numbering |
| `DocumentNumbers` (static) | Formats JOB-00001, CUS-00001 and INV/2026-27/0001. `FinancialYear()` runs April to March. |
| `TextInput` (static) | Trims input and turns blank text into null (`Clean`, `Required`) |

**Number sequences.** `NumberSequenceRepository.NextValueAsync(name)` increments a row in the
`NumberSequences` table **inside the caller's transaction**. Because SQLite transactions here take
the write lock immediately, two saves can never get the same number. Each financial year has its own
invoice sequence (`Invoice/2026-27`), so numbering restarts at 0001 every April.

### 6.4 Validation

Validators in `Core/Validation` are static, pure functions that return a `ValidationErrorList`, a list
of (property name, message) pairs:
- `JobValidator`
- `InvoiceValidator`
- `PaymentValidator`
- `CustomerValidator`
- `ShopProfileValidator`
- `MobileNumber`, which accepts `98765 43210`, `+91-98765-43210` or `098765 43210` and normalises
  them to 10 digits starting with 6 to 9.

The same validators run in two places:
1. In the **service**, which is authoritative: it throws `ValidationException(errors)`.
2. In the **view model**, for instant feedback as the user types. The errors are mapped to bound
   properties through `ValidatableObservableObject` (INotifyDataErrorInfo).

So each rule is written once, in Core, and the UI and the database can never disagree about it.

### 6.5 Exceptions

| Exception | Meaning | The UI shows |
|---|---|---|
| `ValidationException` | Input is wrong. Carries per-field errors. | Red field highlights and messages |
| `BusinessRuleException` | The operation is not allowed now (already issued, fully paid, not found…) | A message box with the friendly text |
| `DuplicateRecordException` | A unique index was violated (raised by `UnitOfWork.SaveChangesAsync`) | A message box |

### 6.6 DTOs and interfaces

- `Core/DTOs` holds **immutable records** that cross the layer boundaries, such as `JobListQuery`,
  `JobListItem`, `JobDetails`, `SaveJobRequest`, `InvoiceListItem`, `InvoiceDocument`,
  `RecordPaymentRequest`, `DashboardSummary` and `PagedResult<T>`.
- View models never receive EF entities.
- `Core/Interfaces` holds `IUnitOfWork`, `IUnitOfWorkFactory`, a repository interface per aggregate,
  and `IExportService`.

---

## 7. Infrastructure layer

`src/EzerDigitals.Infrastructure`: everything that touches the disk.

### 7.1 Persistence
- **`ApplicationDbContext`** applies all `IEntityTypeConfiguration`s from
  `Persistence/Configurations/EntityConfigurations.cs`, which sets lengths, indexes, delete
  behaviours, decimal precision and enum-to-string conversion.
- **`SqliteDatabase.CreateConnectionString`** sets pooling on and a 30-second busy timeout.
- **`UnitOfWorkFactory`** creates one `ApplicationDbContext` from `IDbContextFactory` per unit of
  work. Contexts are never long-lived or shared between screens, which avoids stale tracking and
  threading problems in a desktop app.
- **Read-only queries** use `AsNoTracking` and project straight to DTOs. "ForUpdate" loads track
  entities.

**SQLite-specific facts you must know:**
- **Decimals are stored as TEXT.** SQLite has no decimal type. EF Core stores `decimal` as text, so
  the database **cannot `SUM` or `ORDER BY` money correctly**. Repositories fetch the rows and
  sum or sort money in .NET (for example `GetOutstandingAsync` and the dashboard totals). Keep doing
  this. Never push a money `Sum()` into the SQL query.
- **Enums are stored as strings** (`HasConversion<string>()`), so renaming an enum member is a data
  migration.
- **WAL journal mode**, so the database consists of `ezer-digitals.db` plus `-wal` and `-shm` files.
  Back up all three, with the app closed.
- Microsoft.Data.Sqlite starts transactions as `BEGIN IMMEDIATE`, which takes the write lock at once.
  This is what makes the number sequences safe.

### 7.2 Migrations
- They live in `Persistence/Migrations`: `InitialCreate`, then `AddInvoiceAmountPaid`. A
  `.editorconfig` marks them as generated code, so analysers ignore them.
- `DesignTimeDbContextFactory` lets `dotnet ef` run without starting WPF.
- Applied automatically at start-up, with a backup taken first (section 5).
- **Never edit a migration that has shipped. Add a new one.** See recipe 14.2.

### 7.3 Repositories
Repositories live in the `Repositories/` folder:
- `TechnicianJobRepository`
- `InvoiceRepository`
- `CustomerRepository`
- `SmallRepositories.cs` (shop settings and number sequences)

Search uses `SearchPatterns` to build an escaped `LIKE` pattern. Each list method has a paged
version (`SearchAsync`, 50 rows per page) and an unpaged `List…ForExportAsync` that applies the
**same filter** helper, so an export always matches what is on screen.

### 7.4 CSV export
`Export/CsvWriter.cs` and `Export/CsvExportService.cs` implement `IExportService`.
- Files are **UTF-8 with a BOM**, so Excel shows ₹ and Malayalam or other names correctly.
- Quoting follows RFC 4180.
- Numbers and dates use the **invariant** culture: amounts as `1234.50`, which Excel can total.
- **Formula-injection guard:** text starting with `= + - @` (or tab or CR) gets an apostrophe in
  front, so a customer named `=HYPERLINK(...)` can never run as an Excel formula.
- **Atomic write:** the service writes to a hidden temp file in the same folder, then moves it into
  place. A failed export never leaves a half-written file.

### 7.5 Logging
`Logging/SerilogConfiguration.cs` sets up a daily rolling file at
`Logs\ezer-digitals-YYYYMMDD.log`. The number of days kept comes from `Logs:RetainedFileCount`
(default 31) and levels come from `Serilog:MinimumLevel` in `appsettings.json`. Services log
with source-generated `[LoggerMessage]` methods (for example "Invoice {InvoiceNumber} generated for
job {JobNumber}"). **Customer personal data is not written to the logs**, only document numbers
and amounts.

---

## 8. Presentation layer

`src/EzerDigitals.Presentation`: WPF.

### 8.1 MVVM conventions
- **No logic in code-behind.** `.xaml.cs` files only call `InitializeComponent()`. Behaviour
  lives in view models or in reusable attached behaviours (`Controls/DataGridBehaviors`,
  `Controls/FocusBehavior`).
- View models use CommunityToolkit source generators:
  ```csharp
  [ObservableProperty] public partial string? CustomerName { get; set; }   // C# 14 partial property
  [RelayCommand(CanExecute = nameof(CanSave))] private async Task SaveAsync(CancellationToken ct) { … }
  ```
  Partial properties **cannot have initialisers**. Set defaults in the constructor, or make the
  property nullable.
- **`ViewModelBase`** derives from `ValidatableObservableObject` (INotifyDataErrorInfo). Pages
  override `OnNavigatedToAsync` (load data) and `OnNavigatedFrom` (cancel work).
- Async work is cancelled when you leave a page (`OperationCanceller`). Search boxes are
  debounced by 350 ms (`Debouncer`).

### 8.2 Navigation (pages)
- `MainWindowViewModel` holds the five `NavigationItem`s.
- `NavigationService.NavigateTo<TViewModel>()` creates a **fresh** transient view model through
  `IViewModelFactory`, calls `OnNavigatedToAsync`, and exposes `CurrentViewModel`.
- `MainWindow` shows it in a `ContentControl`. `Resources/Templates/ViewTemplates.xaml` maps each
  view-model type to its view with a `DataTemplate`. **View models never create views.**

### 8.3 Dialog windows
- The job editor, billing window, invoice preview and customer editor are modal windows. They derive
  from `Controls/DialogWindow`, which:
  - keeps the window size inside the screen's working area;
  - sets `Language="en-IN"`;
  - handles `IDialogViewModel.CloseRequested` and `CanClose()`, for the "discard changes?" prompt.
- View models open them through **`IWindowService`** (`ShowJobEditor`, `ShowJobBilling`,
  `ShowInvoicePreview`, `ShowCustomerEditor`). View models never use `new Window()` directly.
- Message boxes go through `IDialogService`, and Save dialogs through `IFileDialogService`. These
  interfaces keep view models testable.
- **`ExportRunner`** is the shared "ask for a file name → run the export → report the result" flow
  used by every Export button.

### 8.4 Screens and their view models

| Screen | View | View model | Notes |
|---|---|---|---|
| Dashboard | `Views/Dashboard/DashboardView` | `DashboardViewModel` | Cards, status breakdown, recent jobs |
| Technician Jobs | `Views/Jobs/TechnicianJobListView` | `TechnicianJobListViewModel` | Search, status chips (`StatusFilterOption`), paging, export |
| Job editor | `Views/Jobs/TechnicianJobEditWindow` | `TechnicianJobEditViewModel` + `JobPartRowViewModel` | Parts are an `ItemsControl` of TextBox rows, not a DataGrid, so the cells always look editable. A new row focuses Part Name (`FocusOnLoad` bound to `IsNewRow`). Save keeps the window open; Submit saves and closes. |
| Job card preview | `Views/Jobs/JobCardPreviewWindow` | `JobCardPreviewViewModel` | Opened by Print in the job editor; shows the FlowDocument and prints it |
| Billing | `Views/Billing/BillingView` | `BillingViewModel` | Two modes, *Awaiting Billing* and *Invoices* (`IsInvoicesMode`), payment-status filters, two exports |
| Job billing | `Views/Billing/JobBillingWindow` | `JobBillingViewModel` + `FeeRowViewModel` | Draft editing with live totals. Once issued, the middle column switches to the **Payments** panel. |
| Invoice preview | `Views/Billing/InvoicePreviewWindow` | `InvoicePreviewViewModel` | Shows the FlowDocument and prints it |
| Customers | `Views/Customers/CustomerView` | `CustomerViewModel` | Search, paging, export |
| Customer editor | `Views/Customers/CustomerEditWindow` | `CustomerEditViewModel` | |
| Settings | `Views/Settings/SettingsView` | `SettingsViewModel` | Shop profile and storage paths |

### 8.5 Styling
`Resources/Theme.xaml` merges:
- `Colors/Colors.xaml`, the colour palette;
- `Styles/*.xaml`: Buttons, Inputs, DataGrid, Badges, Chips, Menus, Windows, Typography, Metrics
  and others.

Use the named styles (for example `SearchTextBoxStyle`, `NumberTextBoxStyle`,
`RowInputTextBoxStyle`, `JobStatusBadge`, `PaymentStatusBadgeStyle`) instead of inline formatting.

Placeholder text is shown through the TextBox `Tag`. Icons are glyphs from the Windows *Segoe Fluent
Icons* / *Segoe MDL2 Assets* fonts (for example `&#xE710;` for Add). They are not shipped files.

### 8.6 Printing
- `Printing/InvoiceFlowDocumentBuilder` turns an `InvoiceDocument` DTO into an A4 `FlowDocument`.
  It includes the shop header, "TAX INVOICE" (when a GSTIN is set) or "INVOICE", a red "DRAFT – NOT
  A VALID INVOICE" title for previews, the lines table, totals, amount in words and the signatory.
- `Printing/JobCardFlowDocumentBuilder` does the same for a job card, from `JobDetails` and `ShopProfile`.
  Printing from the job editor saves unsaved changes first.
- `Printing/DocumentLayout` holds the page setup, colours and table helpers both documents share.
- Table columns are **star-sized only**, because FlowDocument tables lay out badly with fixed widths.
- `PrintService` prints with `PrintDialog`. "Microsoft Print to PDF" gives PDFs.

---

## 9. App layer: the composition root

`src/EzerDigitals.App` produces `EzerDigitals.exe`.

`DependencyInjection/AppHostFactory.cs` registers everything:

| Lifetime | Services |
|---|---|
| Singleton | `ApplicationPaths`, `TimeProvider.System`, all Core services, `IDialogService`, `IWindowService`, `IPrintService`, `IFileDialogService`, `ExportRunner`, `IViewModelFactory`, `INavigationService`, `MainWindowViewModel`, `MainWindow`, `GlobalExceptionHandler` |
| Transient | Every page and dialog view model, so each visit starts fresh |
| Infrastructure (`AddInfrastructure`) | `IDbContextFactory<ApplicationDbContext>`, `IUnitOfWorkFactory`, `IExportService → CsvExportService`, `DatabaseInitializer` |

**`TimeProvider` is injected everywhere** instead of `DateTime.Now`, so tests can freeze the clock.

Other files:
- `App.xaml` merges the Presentation theme.
- `app.manifest` declares per-monitor DPI awareness and supported Windows versions.
- `Assets/EzerDigitals.ico` is the application icon. `installer/tools/New-AppIcon.ps1` regenerates it.

---

## 10. Money, GST and Indian formatting

### Arithmetic: `InvoiceCalculator.Calculate`
```
SubTotal  = round(PartsSubtotal + Labour + OtherFees)
Discount  = min(round(Discount), SubTotal)
Taxable   = SubTotal − Discount
Tax       = round(Taxable × TaxRate / 100)
GrandTotal= Taxable + Tax
round(x)  = Math.Round(x, 2, MidpointRounding.AwayFromZero)   // paise, half away from zero
```
- Money is always `decimal`, never `double`.
- The **same function** produces the live totals on screen, the saved totals and the printed totals,
  so they cannot differ.
- GST is a single rate (default 18% from Settings) on the post-discount amount. **It is not yet split
  into CGST/SGST/IGST** (see section 16).

### Display in ₹ (en-IN)
WPF does **not** use the thread culture for bindings by default. Three things are needed, and all
three are already done:
1. `CultureInfo.DefaultThreadCurrentCulture/UICulture = en-IN` (in `ConfigureIndianFormatting`).
2. Override `FrameworkElement.LanguageProperty` metadata to `en-IN`. Do **not** also override it for
   `FrameworkContentElement`: that property is shared, and the second override crashes at start-up.
3. Set `Language="en-IN"` explicitly on each top-level window (`MainWindow`, `DialogWindow`). Runs
   inside FlowDocuments otherwise showed `$`.

The result is `StringFormat=C` → `₹1,25,000.00` with lakh grouping.
`FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = false` stops
number boxes from reformatting while the user is typing.

---

## 11. Error handling and logging

- **Expected problems** (validation, business rules) are exceptions from Core. View models catch
  them and show them politely. They are logged at Information or Warning level, or not at all.
- **Unexpected exceptions** are caught by `GlobalExceptionHandler`. It logs them at Error level with
  the full stack trace, shows a friendly message, and keeps the app running where possible
  (`DispatcherUnhandledException.Handled = true`).
- **Start-up failures** are logged and shown with the data-folder path, then the app exits.
- Logs: `%LocalAppData%\EzerDigitals\Logs`. The first log line of each run has the app version and
  Windows version.

---

## 12. Testing

```powershell
dotnet test --solution EzerDigitals.sln     # 131 test cases
```

| Project | What it covers |
|---|---|
| `EzerDigitals.Core.Tests` (37 test methods) | `InvoiceCalculator` rounding and discount caps, `AmountInWords` (lakh and crore), `DocumentNumbers` (financial-year boundary), every validator, `MobileNumber` formats, `ApplicationPaths` |
| `EzerDigitals.Infrastructure.Tests` (48 test methods, some run with several inputs) | Real services against **real SQLite files**. Covers: job save and customer matching, part sync, search and paging, draft → issue, numbering, "already issued" rule, payments (partial, full, overpay, remove), customers (duplicate mobile), CSV output (BOM, quoting, injection guard), migrations and pre-migration backup. |

Test infrastructure:
- `TestSupport/TemporaryAppData` creates a temp data folder with a real database and the real
  service graph, then deletes it afterwards.
- A fixed `TestClock` (`TimeProvider`) is set to 28 Nov 2026 10:30 UTC, so dates and invoice numbers
  are deterministic.

The 85 test methods run as 131 test cases, because the multi-input tests run once per input.

**Not automated:** the WPF views (layout, focus, printing). Before each release they are checked by
hand against a demo database. See `Release-Process.md`.

---

## 13. Build, installer and release

```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
```
1. Runs all tests and stops if any fail.
2. Runs `dotnet publish src/EzerDigitals.App -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true`
   → `artifacts\publish\`. That is about 300 files, about 175 MB, and includes the .NET runtime.
3. Builds the WiX MSI from `Package.wxs`:
   - per-machine, into `Program Files\Ezer Digitals`;
   - all files in the publish folder except `.pdb`;
   - advertised Start-menu and Desktop shortcuts;
   - the package version is read from `EzerDigitals.exe`;
   - `MajorUpgrade`, so a newer installer replaces the old version.
4. Builds the Burn bundle from `Bundle.wxs`:
   - the rtfLicense theme, using `License.rtf` and `Logo.png`;
   - a "Launch" button;
   - output: **`artifacts\installer\EzerDigitals-Setup.exe`**.

Rules:
- **Version:** change `<Version>` in `Directory.Build.props` only. The MSI and bundle pick it up.
- **Never change the two `UpgradeCode` GUIDs.** Upgrades depend on them.
- **Stay on WiX 5.x** (licensing, see `docs/owner/04-…`).
- Data in `%LocalAppData%` is never part of the MSI, so install, upgrade and uninstall never
  touch it.
- The full checklist is in [`Release-Process.md`](Release-Process.md).

---

## 14. Recipes for common changes

### 14.1 Add a field to a job (for example "Accessories received")
1. **Core:** add `public string? Accessories { get; set; }` to `TechnicianJob`. Add a length constant
   to `FieldLengths` and the field to `SaveJobRequest` and `JobDetails`. Add a length rule to
   `JobValidator`.
2. **Core:** map it in `TechnicianJobService.SaveJobAsync` (`job.Accessories = TextInput.Clean(...)`)
   and in `ToDetails`.
3. **Infrastructure:** add `HasMaxLength(FieldLengths.Accessories)` in the job configuration, then
   create a migration (14.2).
4. **Presentation:** add an `[ObservableProperty] public partial string? Accessories` to
   `TechnicianJobEditViewModel`. Load it from `JobDetails`, include it in the request, and add a
   TextBox to `TechnicianJobEditWindow.xaml`.
5. Optional: add it to the CSV export (`CsvExportService.ExportJobsAsync`) and the job list projection.
6. **Tests:** extend `TechnicianJobServiceTests` (save, reload, assert).

### 14.2 Create a database migration
```powershell
dotnet tool restore
dotnet ef migrations add AddJobAccessories `
  --project src/EzerDigitals.Infrastructure `
  --startup-project src/EzerDigitals.Infrastructure `
  --output-dir Persistence/Migrations
```
Review the generated `Up()` and `Down()`. Run the app against a **copy** of a real database by
setting `$env:EZERDIGITALS_DATA_DIR`, and confirm the backup appears in `Backups\`.

### 14.3 Add a new page to the left menu
1. Create `XyzViewModel : ViewModelBase` in `ViewModels/Xyz/` and `XyzView.xaml` (a UserControl) in
   `Views/Xyz/`.
2. Add a `DataTemplate` mapping in `Resources/Templates/ViewTemplates.xaml`.
3. Add a `NavigationItem("Xyz", "<glyph>", typeof(XyzViewModel))` in `MainWindowViewModel`.
4. Register `services.AddTransient<XyzViewModel>()` in `AppHostFactory`. Without this, `ValidateOnBuild`
   will not catch the missing registration. The app fails when the page is first opened.

### 14.4 Add a new modal dialog
Create a window deriving from `DialogWindow` and a view model implementing `IDialogViewModel`. Add a
`ShowXyz(...)` method to `IWindowService` and `WindowService`, and register the view model as
transient.

### 14.5 Add a new CSV export
Add a method to `IExportService` and implement it in `CsvExportService` with `CsvWriter`. Add an
unfiltered "ForExport" query that reuses the list's filter helper, and wire an `ExportCommand`
through `ExportRunner`. Add a test in `CsvExportTests`.

### 14.6 Change bill arithmetic or GST
Change **only** `InvoiceCalculator`, and update `InvoiceCalculatorTests` first. Generated invoices
store their totals, so old bills keep their original figures. Check `InvoiceFlowDocumentBuilder` if
new lines must be printed, for example CGST and SGST.

---

## 15. Pitfalls already hit

| Symptom | Cause | Fix / rule |
|---|---|---|
| Visual Studio 2022 cannot load the projects | The .NET 10 SDK needs MSBuild 18 | Use **Visual Studio 2026** or the `dotnet` CLI |
| `dotnet test` does nothing or fails | xUnit v2 and VSTest on .NET 10 | Use xUnit v3 with the Microsoft Testing Platform runner (`global.json`) |
| ₹ shows as `â‚¹`, – as `â€“` | Windows PowerShell 5.1 `Get-Content`/`Set-Content` without `-Encoding` | Always pass `-Encoding utf8`, or edit with a UTF-8-aware tool |
| `$` instead of ₹ in some text | WPF ignores the thread culture | Section 10, all three steps |
| Crash at start-up after adding a Language override | `FrameworkContentElement.LanguageProperty` is the same property | Override it only on `FrameworkElement` |
| DataGrid star columns collapse | Placed inside a horizontal ScrollViewer | Disable horizontal scrolling on that ScrollViewer |
| Invoice table squashed | Fixed column widths in a FlowDocument table | Use star widths only |
| Partial property will not compile with `= new()` | C# partial properties cannot have initialisers | Set it in the constructor, or make it nullable |
| WiX errors ICE38/ICE43/ICE57 | Non-advertised shortcuts in a per-machine install | Advertised shortcuts inside the exe's component |
| Money totals wrong when summed in a query | SQLite stores decimal as TEXT | Sum and sort money in .NET |
| Build error "file is locked" in `bin\Debug` | The app is running from that folder | Close the app, or build with `-c Release` or a different `OutDir` |

---

## 16. Known gaps and recommended next work

In rough priority order:

1. **Bundled .NET runtime is 10.0.5.** A self-contained app does **not** receive .NET security
   updates from Windows Update. Before the next release, build with the latest .NET 10 patch. Newer
   10.0.x runtimes exist, and 10.0.11 is installed on the development PC. Either update the SDK, or
   set `<RuntimeFrameworkVersion>` for the publish, then refresh `licenses/dotnet-runtime/`.
2. **Remove ClosedXML if `.xlsx` export is not wanted.** It is referenced by Infrastructure but
   unused, and with its dependencies it adds about 24 MB to the installer. Remove the
   `PackageReference` and the version in `Directory.Packages.props`, and remove the ClosedXML rows
   from `THIRD-PARTY-NOTICES.txt`. If you keep it, **do not upgrade SixLabors.Fonts to 2.x** (Six
   Labors Split License).
3. **GST compliance on invoices:** split tax into CGST + SGST (intra-state) or IGST (inter-state),
   add HSN/SAC codes per line, and add the place of supply. Confirm the requirements with the shop's
   accountant.
4. **Cancelling a generated invoice / credit notes.** There is currently no way to reverse an issued
   bill.
5. **Automatic scheduled backups.** For example, a daily copy on first start-up of the day using the
   existing SQLite backup API, keeping N copies.
6. **Code-signing certificate** for `EzerDigitals-Setup.exe` and `EzerDigitals.exe`, to remove the
   SmartScreen warning.
7. **UI automation tests** for the main flows. They are only verified by hand today.
8. **Licence screen inside the app**, for example an "About / Licences" link in Settings that opens
   `THIRD-PARTY-NOTICES.txt`.
9. **Multi-user / network use** would need a server database and user logins. That is out of scope
   for the current single-PC design.

---

## 17. Glossary

| Term | Meaning |
|---|---|
| Job | A device received for repair (`TechnicianJob`) |
| Draft bill | An editable invoice with no number yet |
| Generated / Issued bill | A final invoice with an `INV/yyyy-yy/nnnn` number. It cannot be changed. |
| Financial year (FY) | Indian FY, 1 April to 31 March, for example 2026-27 |
| Unit of work | One short-lived DbContext plus transaction for one business operation |
| Composition root | The single place where DI wiring happens (`AppHostFactory`) |
| WAL | SQLite's write-ahead-log journal mode (`-wal` and `-shm` files) |
| MSI / Burn bundle | The Windows Installer package / the WiX `Setup.exe` wrapper around it |
| UpgradeCode | The GUID Windows uses to recognise earlier installs for upgrade |
