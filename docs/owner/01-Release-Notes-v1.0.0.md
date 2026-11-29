# Ezer Digitals 1.0.0: Release Notes

| | |
|---|---|
| Release date | 29 November 2026 |
| Installer | `EzerDigitals-Setup.exe` (about 61 MB) |
| For | Windows 10 or Windows 11, 64-bit |

This is the first release of Ezer Digitals, the shop management and billing application for the
Ezer Digitals electronics shop. It runs on the shop computer and keeps all shop data on that computer.
It needs no internet connection.

---

## What the application does

### Technician jobs
- Record every device a customer brings in for repair: customer, device, serial number or IMEI, and
  the problem reported.
- Each job gets a job number automatically, for example `JOB-00001`.
- Track a job through ten stages: New, Diagnosing, In Progress, Waiting for Parts, Waiting for
  Approval, Ready, Completed, Halted, Cancelled and Closed.
- Add the spare parts used on a job, with quantity and price. Line totals and the parts total update
  as you type.
- Search jobs by job number, customer name or mobile number, and filter them by status.

### Billing
- Jobs that are Ready, Completed or Closed appear in an **Awaiting Billing** list.
- The bill takes its parts from the job automatically. You add a labour and service fee, any other
  fees (for example an urgent charge), a discount and GST.
- **Save Draft** keeps a bill you can still change. **Generate Bill** makes it final and gives it an
  invoice number for the Indian financial year, for example `INV/2026-27/0001`.
- Prints a professional A4 invoice. It shows the amount in words using lakh and crore, and is titled
  "TAX INVOICE" when the shop's GSTIN is set. To save a bill as a PDF, choose
  "Microsoft Print to PDF" when printing.
- All amounts are in Indian Rupees (₹) with Indian digit grouping, for example ₹1,25,000.00.

### Payments
- Record what the customer pays against a generated bill: Cash, UPI, Card, Bank Transfer or Other,
  with an optional reference number.
- Customers can pay in parts. Each bill shows **Unpaid**, **Partially Paid** or **Paid**, along with
  the amount paid and the balance due.
- The application stops you from taking more than the balance due.
- If a payment was entered by mistake, you can remove it. The bill's status updates automatically.

### Customers
- Customers are created automatically the first time a job is saved with a new mobile number. Each
  customer gets an ID, for example `CUS-00001`.
- View, search, add and edit customers, including an alternate mobile number.
- The mobile number identifies the customer, so two customers can never share one.

### Dashboard
- See at a glance: total jobs, new, in progress, pending, ready for pickup and completed.
- See today's and this month's billing, jobs waiting to be billed, draft bills, and unpaid bills with
  the total amount outstanding.
- A list of recent jobs, which you can double-click to open.

### Export to Excel (CSV)
- Export the jobs list, customers, invoices or the payments register to a CSV file that opens in
  Excel.
- Each export includes everything that matches your current search or filter.
- Names and ₹ display correctly, and amounts are plain numbers you can add up in Excel.

### Settings
- Enter the shop name, address, phone, email, GSTIN, default GST rate and invoice footer. These
  details are printed on every bill.
- Shows where the data, logs and backups are stored on this computer.

---

## Installation

Run `EzerDigitals-Setup.exe` and click **Install**. Windows will ask once for administrator
permission. Nothing else needs to be installed. For full steps, see
*03 – Installation, Backup and Support*.

---

## Known limitations in this version

Please read these before using the application for the shop's accounts.

| # | Limitation | What to do |
|---|---|---|
| 1 | **GST is shown as one line** (for example "GST 18%"). The bill does not split tax into CGST + SGST or IGST, and has no HSN/SAC codes or place of supply. | Ask the shop's accountant whether this bill format is acceptable as a GST tax invoice. Until then, treat printed bills as customer receipts. This can be added in a future version. |
| 2 | **A generated bill cannot be cancelled or changed.** There are no credit notes yet. | Check the bill preview before clicking **Generate Bill**. Use **Save Draft** while you are still unsure. |
| 3 | **Nothing can be deleted.** Jobs, customers and bills stay permanently, so there is a complete history. | Set a job to *Cancelled* instead of deleting it. |
| 4 | **Changing a job's parts after its bill is generated does not change the bill.** The bill keeps the parts as they were when it was generated. | Finish the parts list before generating the bill. |
| 5 | **One computer only.** The application is not shared over a network, and has no user logins or passwords. | Use it on one shop PC. Protect that PC with a Windows password. |
| 6 | **No automatic daily backup.** A backup is made automatically only before an upgrade changes the database. | Back up the data folder regularly, as described in document 03. |
| 7 | **Export is CSV only**, not a formatted `.xlsx` file. | CSV opens directly in Excel. Use **File → Save As** in Excel if you need `.xlsx`. |
| 8 | **The installer is not digitally signed.** Windows SmartScreen may show "Windows protected your PC". | Click **More info**, then **Run anyway**. This is expected for software without a code-signing certificate. |

---

## Your data

All shop data is stored only on the shop computer, in `%LocalAppData%\EzerDigitals`. Installing,
upgrading or uninstalling the application never deletes it. Nothing is sent over the internet.
