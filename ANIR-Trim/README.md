# ANIR Trim

A Windows 10 tool that shows you everything on the machine, lets you remove or turn off what you do not want, and puts it back if you change your mind. The interface is Arabic, right to left.

Built for a 4 GB i5-2400 machine on a hard disk, but it runs on any Windows 10 (any build, Home or Pro, 32-bit or 64-bit) and refuses cleanly where something is not there.

## What it does

- Reads the PC and lists, by real name: installed programs, built-in apps, services, scheduled tasks, optional Windows features and startup entries.
- Adds a curated tab of 62 changes that matter on a low-RAM machine (telemetry, ads, background apps, animations), each with a line saying what it is and what happens if it goes.
- Every row carries an icon, whether it is Windows/Microsoft or third-party, and a short reason.
- Takes a restore point and a saved snapshot before every change, and restores any of them with one click.
- Marks every row with a colour that always means the same thing.

## The colours

| Colour | Meaning |
| --- | --- |
| Green | Safe. Removing it harms nothing, and Undo puts it back. |
| Orange | Careful. Reversible, but it may affect a feature. The snapshot is made first. |
| Red | Locked. Windows needs it, or it cannot be put back. The checkbox refuses. |

## What it never touches

Windows Update, Microsoft Defender, Edge and WebView2, the WinSxS component store, drivers, the page file, System Restore, activation, the Store, Xbox services and Game Bar, and SysMain on a hard disk. The "Left alone on purpose" tab says why for each.

## Proving it works

Every action is verified: after each change the program reads the state back from Windows and reports `done` only if the value actually changed. Failures carry Windows' own message and appear in a results window after every apply.

Two ways to check the machine itself:

- The **diagnose** button runs probes (admin, registry write, `sc.exe`, `schtasks`, PowerShell, app enumeration, task enumeration, System Restore) and saves a report.
- `AnirTrim.exe --selftest` disables a real service and a real scheduled task, verifies both actually changed, restores them, and writes the report to `%LOCALAPPDATA%\AnirTrim`.

## What cannot be undone

- Removing an app or a program: it comes back from the Microsoft Store or from its own installer.
- One-shot cleanups (temp files, update cache, DISM component cleanup).
- The two power options, if you tick them.

Everything else is restored by Undo, from the snapshot taken before the change.

## Requirements

- Windows 10, any edition and build, x64 or x86.
- .NET Framework 4.6.2 or newer (every Windows 10 since 2016 has it).
- Administrator rights: the program asks for them when it starts.

## Build

```
cd src
dotnet build -c Release
```

The project targets .NET Framework 4.6.2 and WinForms, so it builds on Windows without extra SDKs, and cross-builds elsewhere with the .NET SDK plus the reference assemblies package.

## Notes

- A restore point needs System Restore turned on. Windows also limits Checkpoint-Computer to one restore point per day by default; when that blocks it, the snapshot is still written and Undo still works.
- Services and startup changes take effect immediately; some interface changes show after signing out.
- Technical names stay as Windows writes them (service names, package names, registry paths, DISM features) with the Arabic explanation beside them. The snapshot log file is technical English; Windows' own dialogs follow the system language.
- Nothing here is applied to the Windows image. It runs on an installed Windows 10.
