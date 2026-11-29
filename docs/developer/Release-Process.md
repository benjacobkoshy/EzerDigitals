# Ezer Digitals: Release Process

Follow this checklist for every release that goes to the shop. Copy it into the release ticket or
commit message and tick each item.

## 1. Prepare
- [ ] All changes are merged to `main` and the working tree is clean (`git status`).
- [ ] Bump `<Version>` in `Directory.Build.props` using semantic versioning:
  - **patch** (1.0.1) for fixes only;
  - **minor** (1.1.0) for new features;
  - **major** (2.0.0) for breaking data or workflow changes.
- [ ] Add a section to `CHANGELOG.md` and write `docs/owner/01-Release-Notes-vX.Y.Z.md`.
- [ ] **.NET patch level:** check the latest .NET 10 servicing release
  (https://dotnet.microsoft.com/download/dotnet/10.0). Make sure the publish uses it, by updating the
  SDK or setting `RuntimeFrameworkVersion`. Self-contained apps do not get .NET security fixes from
  Windows Update.
- [ ] **Dependencies:** review `Directory.Packages.props` updates. Stay on the 10.0.x line for EF
  Core and Microsoft.Extensions, and on WiX **5.x**.
  - If any package was added or updated, check its licence:
    `grep "<license" %USERPROFILE%\.nuget\packages\<id>\<ver>\*.nuspec`
  - Update `THIRD-PARTY-NOTICES.txt` and `docs/owner/04-Third-Party-Software-and-Licences.md`.
  - If the .NET runtime version changed, refresh the files in `licenses/dotnet-runtime/` from
    `%USERPROFILE%\.nuget\packages\microsoft.netcore.app.runtime.win-x64\<ver>\`.
- [ ] If the database schema changed, a **new** migration exists (shipped migrations are never
  edited).

## 2. Build
```powershell
powershell -ExecutionPolicy Bypass -File installer\build-installer.ps1
```
- [ ] All tests pass. The script stops if any fail.
- [ ] Build shows 0 warnings.
- [ ] `artifacts\installer\EzerDigitals-Setup.exe` was produced.

## 3. Verify by hand (about 20 minutes)
Use a **copy of a recent shop database** in a scratch folder:
```powershell
$env:EZERDIGITALS_DATA_DIR = "C:\Temp\ezer-release-check"
& "artifacts\publish\EzerDigitals.exe"
```
- [ ] The app starts. If the schema changed, a pre-migration backup appears in `Backups\`.
- [ ] Dashboard figures look plausible.
- [ ] Create a job with two parts. Totals are correct and the job number is the next in sequence.
- [ ] Bill it: Save Draft → Preview (shows DRAFT) → Generate Bill. The invoice number is correct for
  the financial year.
- [ ] Print to "Microsoft Print to PDF". Check ₹ formatting, amount in words and shop details.
- [ ] Record a part payment, then the full balance. Statuses change Unpaid → Partially Paid → Paid.
  Remove one payment.
- [ ] Each Export button produces a CSV that opens correctly in Excel.
- [ ] Customers: add, edit, and confirm the duplicate-mobile rejection.

On a test PC or virtual machine (needs administrator rights):
- [ ] A clean install works, the desktop shortcut starts the app, and Settings shows version X.Y.Z.
- [ ] Upgrade over the previous version keeps all data.
- [ ] Uninstall removes `Program Files\Ezer Digitals` and leaves `%LocalAppData%\EzerDigitals`.

## 4. Deliver
- [ ] Tag the release: `git tag vX.Y.Z` and push the tag.
- [ ] Archive `EzerDigitals-Setup.exe` together with its SHA-256 hash:
  `Get-FileHash artifacts\installer\EzerDigitals-Setup.exe`.
- [ ] Give the shop the installer plus the PDFs of `docs/owner/*` (build them with
  `docs\tools\build-pdfs.ps1`).
- [ ] Remind the shop to **back up before upgrading** (owner document 03, section 5).
