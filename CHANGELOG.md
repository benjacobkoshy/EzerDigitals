# Changelog

All notable changes to Ezer Digitals are recorded here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- **Job card printing:** a **Print** button (Ctrl+P) in the job window opens a preview of an A4 job
  card for the customer, ready to print. Unsaved changes are saved first.

## [1.0.0] - 2026-11-29

First release.

### Added
- **Technician jobs:**
  - create and edit jobs with customer, device and problem details;
  - ten-stage status workflow;
  - spare parts with live line and parts totals;
  - search by job number, customer or mobile, with multi-select status filters and paging.
- **Customers:**
  - created automatically from jobs by mobile number;
  - list, search, add and edit;
  - alternate mobile number;
  - a duplicate mobile number is rejected, naming the existing customer.
- **Billing:**
  - an "Awaiting Billing" list (Ready, Completed or Closed jobs);
  - draft bills;
  - labour fee, other fees, discount and GST;
  - generated bills numbered per Indian financial year (`INV/2026-27/0001`);
  - A4 printable invoice with the amount in words in lakh/crore, and PDF via "Microsoft Print to PDF".
- **Payments:**
  - Cash, UPI, Card, Bank Transfer and Other, with a reference number;
  - partial payments;
  - Unpaid, Partially Paid and Paid statuses;
  - overpayment is blocked;
  - remove a payment to correct mistakes.
- **Dashboard:** job counts by stage, today's and this month's billing, awaiting billing, drafts,
  unpaid bills and the outstanding amount, recent jobs.
- **CSV export:**
  - jobs, customers, invoices and the payments register;
  - Excel-friendly UTF-8 output;
  - a formula-injection guard.
- **Settings:** shop profile printed on invoices (name, address, phone, email, GSTIN, default GST
  rate, footer) and the storage locations.
- Indian Rupee formatting throughout (₹, lakh grouping).
- Automatic database migrations, with a backup before each migration.
- Daily rolling log files, kept for 31 days.
- **WiX installer** (`EzerDigitals-Setup.exe`):
  - self-contained, so no .NET installation is needed;
  - Start-menu and desktop shortcuts;
  - in-place upgrades.
- Third-party licence notices shipped in the installation folder.
- 131 automated tests.

### Known limitations
See `docs/owner/01-Release-Notes-v1.0.0.md`, "Known limitations".
