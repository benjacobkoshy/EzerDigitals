# Ezer Digitals 1.0.0: User Guide

This guide explains how to use Ezer Digitals in the shop, from receiving a device to taking payment.

---

## 1. Getting started

### Opening the application
Double-click **Ezer Digitals** on the desktop, or find it in the Start menu.

Only one copy can be open at a time. If you open it again, a message tells you it is already
running. Switch to it from the taskbar.

### First-time setup: enter your shop details
Do this once before printing any bill.

1. Click **Settings** in the left menu.
2. Fill in **Shop Name** (required), **Address**, **Phone**, **Email** and **GSTIN**.
   - Enter the GSTIN as 15 characters, for example `32ABCDE1234F1Z5`. When a GSTIN is set, bills
     are printed as **TAX INVOICE**. Without one, they are printed as **INVOICE**.
3. Set the **Default GST Rate (%)**, normally 18. New bills start with this rate.
4. Optionally enter an **Invoice Footer**, for example "Thank you for your business. Warranty on
   parts as per manufacturer."
5. Click **Save Shop Details**.

### Moving around
The left menu has five pages: **Dashboard**, **Technician Jobs**, **Billing**, **Customers** and
**Settings**.

In every list:
- Type in the search box to filter as you type, or press **Enter** to search straight away.
- **Double-click** a row to open it, or **right-click** a row for more options.
- Lists show 50 rows per page. Use **‹ Previous** and **Next ›** to move between pages.
- Click the refresh button (↻) to reload.

---

## 2. The daily workflow

```
 Customer brings device ──► New Job ──► Repair (update status, add parts) ──► Ready
                                                                                │
      Customer collects ◄── Print bill ◄── Record payment ◄── Generate bill ◄──┘
```

---

## 3. Technician jobs

### Creating a job when a customer brings in a device
1. Go to **Technician Jobs** and click **New Job**. You can also click **New Job** on the Dashboard.
2. Fill in **Customer & Job**:
   - **Mobile Number** (required). You can type it any common way: `98765 43210`,
     `+91 98765 43210` or `098765-43210`. It must be a valid Indian mobile number of 10 digits
     starting with 6, 7, 8 or 9.
   - **Customer Name** (required) and **Customer Address**.
   - **Job Status** starts as *New*.
3. Fill in **Device Information**: Device Category, Brand, Model and **Serial Number / IMEI**.
4. Enter **Problem Reported** (required): what the customer says is wrong.
5. Click **Submit** to save and close, or **Save** to save and keep the window open.

The job gets its number (for example `JOB-00014`) when it is first saved.

> **Returning customers.** If the mobile number belongs to an existing customer, the job is linked to
> that customer automatically. The name and address you type replace the ones on the customer's
> record. Check them before saving.

### Updating a job during repair
Open the job by double-clicking it in the list. Then:

- **Change the status** as work progresses:

  | Status | Meaning |
  |---|---|
  | New | Received, not started |
  | Diagnosing | Finding the fault |
  | In Progress | Being repaired |
  | Waiting for Parts | Parts ordered |
  | Waiting for Approval | Waiting for the customer to approve the cost |
  | Halted | Work paused |
  | Ready | Repaired, ready for pickup and billing |
  | Completed | Handed back to the customer |
  | Closed | Finished and filed |
  | Cancelled | Customer declined, or the job will not be done |

- **Add Service Notes**: the technician's diagnosis and the work done.
- **Add spare parts**: click **Add Part**. A new row appears with the cursor in **Part Name**. Fill in:
  - **Part ID** (optional, your own part code)
  - **Part Name** (required)
  - **Qty** (required, at least 1)
  - **Description** (optional)
  - **Unit Price (₹)**

  The row **Total** and the **Parts Total** update as you type. Press **Tab** to move to the next box.
  Click the bin icon at the end of a row to remove that part.

Click **Save** or **Submit** to keep your changes. **Cancel** closes the window without saving. If
there are unsaved changes, it asks you first.

### Printing a job card for the customer
Open the job and click **Print** (or press **Ctrl+P**). A preview of the job card opens. Check it, then
click **Print** in the preview and choose the printer. Any unsaved changes are saved first, so a new
job gets its number before it is printed.

- The job card is A4 and shows the shop details, job number, date and status, the customer, the device,
  Problem Reported, **Service Notes**, the parts with their prices, and space for both signatures.
- The customer will read the Service Notes, so check them before printing.
- To save a PDF instead, choose **Microsoft Print to PDF** as the printer.
- A job card is not a bill. To charge the customer, generate a bill (section 4).

### Finding jobs
- **Search** by job number, customer name or mobile number.
- **Filter by status** with the status chips above the list. You can select several at once.
- **Clear search and filters** shows all jobs again.
- **Export CSV** saves the jobs currently shown (all pages) to a file for Excel.

---

## 4. Billing

### Which jobs can be billed
A job appears under **Billing → Awaiting Billing** when its status is **Ready**, **Completed** or
**Closed** and it has no generated bill yet.

### Creating a bill
1. Go to **Billing**, choose **Awaiting Billing**, and click **Bill** on the job. You can also
   right-click a job in Technician Jobs and choose **Billing…**.
2. The **Job Billing Screen** opens:
   - **Job Parts (from the job)** lists the parts and prices from the job. To change them, edit the job.
   - **Labour & Service Fee (₹)**: the repair charge.
   - **Other Fees / Surcharges**: click **+ Add Other Fee** for each extra charge, with a name and amount.
   - **Discount (₹)**: cannot be more than the subtotal.
   - **GST Rate (%)**: starts at the default rate from Settings.
3. The **Invoice Summary** shows the parts subtotal, labour, other fees, discount, GST and
   **TOTAL DUE**. GST is calculated on the amount after the discount.
4. Choose what to do next:
   - **Save Draft**: keeps the bill so you can still change it. Drafts are listed under
     Billing → Invoices with status *Draft*.
   - **Preview Invoice**: shows the printed bill without saving anything. A draft preview is marked
     "DRAFT – NOT A VALID INVOICE".
   - **Generate Bill**: makes the bill **final**. It gets an invoice number, for example
     `INV/2026-27/0004`.

> **Generating a bill is permanent.** After **Generate Bill** you cannot change or cancel the bill.
> Use **Preview Invoice** to check it first.

Invoice numbers restart from 0001 each financial year (April to March), for example
`INV/2027-28/0001` from 1 April 2027.

### Printing a bill or saving it as a PDF
- In the billing window, click **Print Invoice**. In **Billing → Invoices**, you can also right-click
  a bill and choose **Print invoice** or **Preview invoice**.
- To save a PDF, for example to send on WhatsApp or email, choose **Microsoft Print to PDF** as the
  printer.
- The bill is A4 and shows the shop details, customer, job number and device, every line item, the
  totals, the amount in words (for example "Rupees Two Thousand Two Hundred Seventy Seven and
  Forty Paise Only") and a space for the authorised signatory.

### Finding bills
**Billing → Invoices** lists all drafts and generated bills, with **Amount**, **Paid**, **Balance**
and **Payment** status.
- Search by invoice number, job number, customer name or mobile number.
- Filter by **Unpaid**, **Partially paid** or **Paid** to see who still owes money.

---

## 5. Payments

You can take payments only on a **generated** bill, not a draft.

### Recording a payment
1. Open the bill. Either double-click it in **Billing → Invoices**, or right-click it and choose
   **Record payment…**.
2. In the **Payments** panel:
   - **Amount (₹)**: type the amount received, or click **Full balance** to fill in the whole
     amount due.
   - **Method**: Cash, UPI, Card, Bank Transfer or Other.
   - **Reference**: optional, for example the UPI transaction ID, card slip number or cheque number.
3. Click **Record Payment**.

The panel shows **Bill total**, **Paid** and **Balance due**, and lists every payment received. The
bill's status changes automatically:

| Paid so far | Status |
|---|---|
| Nothing | Unpaid |
| Part of the total | Partially Paid |
| The full total | Paid ("This bill is fully paid.") |

You cannot take more than the balance due.

### Correcting a mistake
Click the **✕** next to a payment in the list to remove it. The paid amount and status are
recalculated.

---

## 6. Customers

- Customers are added **automatically** when you save a job with a new mobile number.
- To add one by hand, go to **Customers** and click **New Customer**.
- To edit a customer, double-click them, or right-click and choose **Edit customer**. You can change
  the name, mobile number, **Alternate Mobile** and address.
- Search by name, customer ID or either mobile number.
- The **Jobs** column shows how many jobs each customer has had.
- Two customers cannot have the same mobile number. If you try, the message tells you which customer
  already has it.
- **Export CSV** saves the customer list for Excel.

---

## 7. Dashboard

The Dashboard opens first and shows the shop at a glance:

- **Total Jobs, New Jobs, In Progress, Pending Jobs, Ready for Pickup, Completed Jobs**
- **Today's Billing** and **This Month's Billing**: totals of generated bills
- **Jobs awaiting billing**, **Draft bills**, and **Unpaid bills** with the total amount outstanding
- **Jobs by Status** and **Recent Jobs**. Double-click a recent job to open it.

---

## 8. Exporting to Excel

| Page | Button | What is exported |
|---|---|---|
| Technician Jobs | Export CSV | Jobs matching the current search and status filter |
| Customers | Export CSV | Customers matching the current search |
| Billing | Export Invoices | Bills matching the current search and filters, with paid and balance amounts |
| Billing | Export Payments | Every payment received, with date, bill, customer, method and reference |

Choose where to save the file, then open it in Excel. To keep an Excel workbook, use
**File → Save As → Excel Workbook (.xlsx)** in Excel.

---

## 9. Messages you may see

| Message | What it means |
|---|---|
| "Enter a valid 10-digit mobile number (starting with 6, 7, 8 or 9)." | Check the mobile number. |
| "Discount cannot be more than the bill subtotal." | Lower the discount. |
| "The bill total is ₹0.00. Add parts, a labour fee or other fees…" | A bill must have something to charge. |
| "Payment amount cannot be more than the balance due…" | The amount is more than what is still owed. |
| "Invoice … is already fully paid." | No balance is left on that bill. |
| "Ezer Digitals is already running." | Switch to the open window from the taskbar. |

If something unexpected goes wrong, the application shows a message and writes the details to its log
file. See *03 – Installation, Backup and Support* for what to send to your support contact.
