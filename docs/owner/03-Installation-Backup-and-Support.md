# Ezer Digitals 1.0.0: Installation, Backup and Support

---

## 1. Computer requirements

| | |
|---|---|
| Operating system | Windows 10 or Windows 11, **64-bit** |
| Disk space | About 200 MB for the application, plus space for shop data (usually a few MB per year) |
| Screen | At least 1024 × 640. 1920 × 1080 is recommended. |
| Printer | Any printer that can print A4. "Microsoft Print to PDF", built into Windows, saves bills as PDF files. |
| Internet | Not needed |
| Other software | None. Everything the application needs is included in the installer. |

---

## 2. Installing

1. Copy `EzerDigitals-Setup.exe` to the shop computer and double-click it.
2. If Windows shows **"Windows protected your PC"**, click **More info**, then **Run anyway**. This
   happens because the installer is not digitally signed. It is expected.
3. Read the notice and click **Install**.
4. When Windows asks *"Do you want to allow this app to make changes to your device?"*, click **Yes**.
5. When setup finishes, click **Launch**.

The application is installed in `C:\Program Files\Ezer Digitals`. Shortcuts are added to the desktop
and the Start menu.

> **Important: one Windows user account.** Shop data is stored inside the Windows user account
> that runs the application. If someone signs in to the computer with a different Windows account,
> they will see an empty application. Always use the same Windows account for the shop.

---

## 3. Upgrading to a new version

Run the new `EzerDigitals-Setup.exe`. It replaces the old version automatically. You do not need to
uninstall first, and all shop data is kept.

If the new version changes how data is stored, the application first makes a safety copy of the
database in the `Backups` folder (see below).

---

## 4. Where the shop's data is kept

Everything is in this folder on the shop computer:

```
%LocalAppData%\EzerDigitals
```

To open it, press **Windows key + R**, type `%LocalAppData%\EzerDigitals` and press **Enter**. The
**Settings** page in the application also shows the exact folder paths.

| Item | What it is |
|---|---|
| `ezer-digitals.db` | **The database**: all jobs, customers, bills and payments |
| `ezer-digitals.db-wal`, `ezer-digitals.db-shm` | Working files that belong to the database. They may not always be there. |
| `Logs\` | Daily log files, kept for 31 days, used for troubleshooting |
| `Backups\` | Safety copies made automatically before an upgrade |

---

## 5. Backing up (please do this every week)

The application does **not** make automatic daily backups. If the computer's disk fails or the
computer is lost, only a backup can bring the shop data back.

1. **Close Ezer Digitals** completely.
2. Open `%LocalAppData%\EzerDigitals`.
3. Copy **every file whose name starts with `ezer-digitals.db`** to a USB drive, an external disk, or
   a cloud folder such as Google Drive or OneDrive.
4. Put the date in the backup folder name, for example `EzerDigitals-Backup-2026-12-06`.

Keep at least the last four weekly backups. Copying the files while the application is open can give
an incomplete backup, so always close the application first.

---

## 6. Restoring a backup, or moving to a new computer

1. Install Ezer Digitals on the computer, start it once, then **close it**.
2. Open `%LocalAppData%\EzerDigitals`.
3. Delete the `ezer-digitals.db`, `ezer-digitals.db-wal` and `ezer-digitals.db-shm` files there.
4. Copy the backed-up `ezer-digitals.db*` files into the folder.
5. Start Ezer Digitals. Your jobs, customers and bills will be back.

---

## 7. Uninstalling

Open **Windows Settings → Apps → Installed apps**, find **Ezer Digitals** and click **Uninstall**.

Uninstalling removes the program but **keeps the shop data**. To remove the data as well, back it up
first, then delete the `%LocalAppData%\EzerDigitals` folder by hand.

---

## 8. Troubleshooting

| Problem | What to do |
|---|---|
| "Ezer Digitals is already running" | The application is already open. Switch to it from the taskbar. If you cannot see it, restart the computer. |
| The application shows an error when it starts | Restart the computer and try again. If it still fails, contact support and send the latest log file (see below). |
| Bills print in the wrong size | In the print dialog, choose paper size **A4**. |
| The ₹ symbol or names look wrong in Excel | Open the CSV file by double-clicking it. Do not paste it as text. |
| All data has disappeared | Check that you are signed in to Windows with the usual shop account (see section 2). If you are, restore the latest backup (section 6). |

### Sending information to support
1. Open `%LocalAppData%\EzerDigitals\Logs`.
2. Send the most recent file, named like `ezer-digitals-20261129.log`.
3. Describe what you were doing when the problem happened.

Log files record what the application did and any errors. They do **not** contain the database. Do
not send `ezer-digitals.db` to anyone unless you trust them with the shop's customer data.

---

## 9. Support contact

| | |
|---|---|
| Support provided by | ______________________ |
| Phone / WhatsApp | ______________________ |
| Email | ______________________ |
| Support period | ______________________ |
