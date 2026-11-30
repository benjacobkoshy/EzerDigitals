# Ezer Digitals 1.0.0: Third-Party Software and Licences

This document explains, in plain language, which outside software Ezer Digitals is built with, and
whether anything about it needs your attention. The formal legal notices are in
`THIRD-PARTY-NOTICES.txt`, which is installed with the application in `C:\Program Files\Ezer Digitals`.

---

## Summary

| Question | Answer |
|---|---|
| Does the shop need to buy any licence to use Ezer Digitals? | **No.** All the outside components are free open-source software. |
| Are there yearly fees or subscriptions? | **No.** |
| Does anything restrict commercial use in a shop? | **No.** All the licences allow commercial use. |
| Does the shop have to publish the application's source code? | **No.** None of the licences require this. |
| Is anything needed to stay compliant? | Keep `THIRD-PARTY-NOTICES.txt` and the `Licenses` folder with the application. The installer already does this. |

---

## Components used

### Installed with the application

| Component | What it does in Ezer Digitals | Licence |
|---|---|---|
| Microsoft .NET 10 runtime and WPF | The platform the application runs on, and its windows and screens | MIT |
| Microsoft Entity Framework Core | Reads and writes the shop database | MIT |
| Microsoft.Data.Sqlite | Connects to the SQLite database | MIT |
| SQLite | The database engine that stores the shop data | Public domain |
| SQLitePCLRaw | Packages the SQLite engine for .NET | Apache 2.0 |
| Microsoft.Extensions (Hosting, Configuration, Logging and others) | Application start-up, settings and internal wiring | MIT |
| CommunityToolkit.Mvvm | Connects the screens to the application logic | MIT |
| Serilog (with File, Hosting and Configuration add-ons) | Writes the troubleshooting log files | Apache 2.0 |
| ClosedXML, with DocumentFormat.OpenXml, ExcelNumberFormat, RBush and SixLabors.Fonts | Excel-workbook library, included for a planned Excel export. *Not used in version 1.0.0* (see Note 3 below). | MIT / Apache 2.0 |

### Used only by the installer

| Component | What it does | Licence |
|---|---|---|
| WiX Toolset 5.0.2 | Builds `EzerDigitals-Setup.exe` and runs the setup wizard | Microsoft Reciprocal License (MS-RL) |

### Used only by the developer, not delivered to the shop
xUnit, Microsoft Test SDK and the Entity Framework tools are used to build and test the application
on the developer's computer. They are not part of what is installed.

---

## What the licences mean

- **MIT** and **Apache 2.0** are permissive licences. Anyone may use, copy and sell software built
  with them, including for business. The only conditions are to keep the authors' copyright and
  licence notices with the software, and not to use their trademarks. Apache 2.0 also grants a patent
  licence. Ezer Digitals meets these conditions by installing `THIRD-PARTY-NOTICES.txt`.
- **Public domain** (SQLite) has no conditions at all.
- **MS-RL** (WiX Toolset) applies only to WiX's own files inside the installer. If someone *changed*
  WiX's files and distributed them, they would have to share those changes. Ezer Digitals uses WiX
  unchanged, so there is nothing to do. MS-RL does not affect the Ezer Digitals application itself.

---

## Points that need attention

### Note 1. WiX Toolset version: no fee (no action needed)
Newer versions of WiX Toolset (version 6 and later) require businesses that earn money from their
installers to pay an "Open Source Maintenance Fee". Ezer Digitals deliberately uses **WiX 5.0.2**,
which has no fee. **Future updates must keep using WiX 5.x**, unless the fee is accepted and paid.

### Note 2. Microsoft software and Windows fonts (no action needed)
The application uses the Windows fonts *Segoe UI* and *Segoe Fluent Icons*. They come with Windows
and are not copied by the application, so no font licence is needed. The .NET runtime is
included under Microsoft's MIT licence, which allows this.

### Note 3. Unused Excel library (recommendation)
The ClosedXML library and the libraries it depends on are included in version 1.0.0, but the
application does not use them yet. Exports are CSV files. They are licensed MIT and Apache 2.0, so
there is **no licence problem**, but they add about 24 MB to the installation. The developer
recommends removing them in the next update unless an Excel-workbook (`.xlsx`) export is wanted.

### Note 4. SixLabors.Fonts version (for future updates)
SixLabors.Fonts version 1.0.0, used by ClosedXML, is Apache 2.0. Versions **2.0 and later** use the
"Six Labors Split License", which can require a paid licence for businesses above a certain size. If
ClosedXML is kept, future updates must be checked so they do not move to SixLabors.Fonts 2.x
without a review.

### Note 5. Ownership of Ezer Digitals itself (to agree separately)
This document covers only the outside components. Who owns the Ezer Digitals application, and the
terms under which the shop uses it, should be agreed in writing between the shop and the developer.
That covers copyright in the source code, the support period and future changes. The text on the
first page of the setup wizard is a short general notice, not such an agreement.

---

*This is a plain-language summary prepared by the developer. It is not legal advice. The licence
texts in `THIRD-PARTY-NOTICES.txt` are the authoritative terms.*
