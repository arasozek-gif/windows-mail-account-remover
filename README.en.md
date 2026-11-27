<div align="center">

# VERIDEO Account Cleaner

**A free, open-source tool that finds the Gmail and Microsoft account traces left on a Windows computer and deletes only what you select and confirm.**

[Türkçe](README.md) · Version 2.1.1 · Windows 10 / 11 · MIT licence

</div>

---

> [!WARNING]
> **This program deletes permanently.** Deleted browser profiles, saved password rows and credential entries do not go to the Windows Recycle Bin.
> If you may want to undo, tick **"Silmeden önce yedek al"** (back up before deleting) before you delete.
> The program is an **early version**: it has been tested with its own tests and sample data, not on many real computers. Back up important data before first use.

---

## What it is for

On a computer that is shared, handed over or about to be given to someone else, previous users' Gmail accounts may still be signed in or saved in the browsers and in Windows. Finding these traces one by one is hard.

Account Cleaner scans the computer and lists the traces it finds by account address. You decide which ones are deleted.

![Account Cleaner](docs/ekran.png)

<sub>The screenshot was made with sample data. The interface shown is Turkish.</sub>

---

## What it finds and what it deletes

| Finding | Where | What deleting does |
|---|---|---|
| **Account signed in to a browser** | Chrome, Edge, Brave, Vivaldi, Yandex, Opera profiles | The **whole** browser profile is deleted (bookmarks, history and extensions included). |
| **Saved passwords** | Rows in the browser's password store whose user name is a Gmail address | Only those rows are deleted; other sites stay. |
| **Autofill and address cards** | Gmail addresses remembered by the browser | Only that address's entries are deleted. |
| **Firefox: Google cookies and logins** | Google cookies and saved Google logins in Firefox profiles | The Google session ends; saved Google logins are deleted. |
| **Windows credentials** | Account entries in the Windows Credential Manager | That credential entry is deleted. |

The program scans **all Windows users** on the computer, so it runs with administrator rights.

---

## Safety principles

- **It never reads passwords.** It only checks which row belongs to which account; password values are not touched.
- **Nothing is deleted without your confirmation.** You tick the entries, and a confirmation window shows what will be deleted.
- **Locked rows to protect your account:** if a browser is syncing with the account, the synced password and autofill rows are shown greyed out and **cannot be deleted**. Deleting them could delete them from the account too, or they could come back. In that case the program suggests deleting that browser's signed-in profile row instead. If Firefox Sync is on, saved logins are not touched either.
- **Browsers are closed before deleting:** if the browser concerned is open, the program asks it to close and ends it if it does not. Only browsers in this Windows session are closed. Unsaved tab contents may be lost.
- **Backup:** with "Silmeden önce yedek al" (back up before deleting) ticked, every file is copied to `Documents\VERIDEO Hesap Temizleyici Yedek` before it is changed. If the backup fails, that entry is not deleted.
- **No internet connection is used;** no data is sent anywhere.

---

## Undoing

There is no "undo" button. The only way to bring something back is the backup taken before deleting: with the browser closed, the files in the backup folder can be copied back to their original places by hand. Without a backup, deletion cannot be undone.

The account itself (the Gmail or Microsoft account) is **not** deleted; only its traces on this computer are removed.

---

## Installation and use

1. Download and run the setup file: ⬇ [VERIDEO-Hesap-Temizleyici-Kurulum-2.1.1.exe](https://github.com/arasozek-gif/windows-mail-account-remover/releases/download/v2.1.1/VERIDEO-Hesap-Temizleyici-Kurulum-2.1.1.exe) (all versions: [Releases](../../releases)). The program installs into `Program Files\VERIDEO\Hesap Temizleyici`.
2. Open the program; it asks for administrator rights. It scans automatically when it opens.
3. Pick an account in the **Adres** (address) list at the top, or view all entries.
4. Tick the rows you want to delete. Optionally switch on **Silmeden önce yedek al** (back up before deleting).
5. Press **Seçilenleri sil** (delete selected), read the confirmation window and confirm.
6. The result for each entry is written to the log.

**Requirements:** Windows 10 or 11 and .NET Framework 4.8 (built into Windows 10 and 11). Administrator rights.

**Uninstalling:** from Windows "Apps".

The interface is currently in Turkish.

---

## Building from source

No Visual Studio needed; the .NET Framework compiler that comes with Windows is used.

```
powershell -ExecutionPolicy Bypass -File build.ps1
bin\HesapTemizleyici-test.exe /oztest
```

- `build.ps1` produces three files: the program, a single-file setup program, and a console test version that does not ask for administrator rights.
- `/oztest` runs the program's own tests (including deletion, on temporary sample databases; it does not touch real browser data and only reads when it scans the computer).
- `/liste` scans without opening a window and prints what it finds; nothing is deleted.
- `tools/EkranOrnegi.cs` draws the README screenshot with made-up data.

---

## Licence

The source code is offered under the [MIT licence](LICENSE). The "VERIDEO" name and logo are not covered by this licence; modified versions of the program should not be distributed under this name and logo.

The program is provided "as is". The developer cannot be held liable for losses arising from deleted data.

---

<sub>Gmail, Google, Chrome, Microsoft, Edge, Windows, Firefox, Brave, Vivaldi, Yandex and Opera are trademarks of their respective owners. This project is not affiliated with or endorsed by any of these companies.</sub>
