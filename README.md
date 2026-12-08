# Antigravity Chat Migrator (Portable)

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6.svg)](#requirements)
[![Donate via Saweria](https://img.shields.io/badge/Donate-Saweria-faae2b.svg)](https://saweria.co/ekahary)

A lightweight, single-file portable Windows utility to **export, import, and map** [Antigravity](https://antigravity.google/) conversation history between devices—without overwriting existing chats.

> [!NOTE]
> Supports both **Antigravity Agentic App** and **Antigravity IDE** (stored under `%USERPROFILE%\.gemini\antigravity\`).

## Features

- **Selective Export to `.zip` (v2):** Filter by **Source (`IDE` / `Agentic App`)**, **Origin Device**, or search by **Title / UUID**, sort columns, and pack `conversations/*.db` (including active `.db-wal`/`.db-shm`), `brain/<uuid>/`, `annotations/*.pbtxt`, and `chapter_titles/*.pb`.
- **Safe Merge Import:**
  - Never overwrites unrelated conversations.
  - Uses **SHA-256** (`manifest.txt` & `migrator_sync.txt`) to detect `New`, `Updated`, `Skipped`, and `Conflict` files.
  - Automatically backs up local files to `.gemini/antigravity/migrator_backups/<timestamp>/` before overwriting (keeps the 3 latest sets).
  - Validates UUIDs and SHA-256 hashes before extracting.
- **Controlled Index Rebuild:** Optionally rebuilds `conversation_summaries.db` only when new chats are added, with a **Restore Index Backup** button.
- **Safe Process Closing:** Gracefully closes `Antigravity` / `language_server` (`CloseMainWindow`, waits up to 10s) before file operations, with an optional Force Kill prompt.
- **Recycle Bin Delete:** Moves deleted conversations to the Windows Recycle Bin instead of permanent deletion.
- **Map Project Folder:** Scans imported `transcript.jsonl` logs for old project paths and creates Windows Directory Junctions (`mklink /J`) to your local project folder.

## Requirements

- Windows 10 / 11 (.NET Framework 4.x built-in—no extra runtime or installation required).

## Usage

1. Download `AntigravityChatMigrator.exe` from Releases (or build it yourself using `build.ps1`).
2. **SmartScreen Notice:** Since the portable `.exe` is unsigned, Windows may show *"Windows protected your PC"*. Click **More info → Run anyway**.
3. **3-Step Workflow:**
   - **Export Chats:** Select conversations → **Export Selected to ZIP...**
   - **Import Chats:** On the target device, click **Select ZIP & Import...** → review preview → confirm.
   - **Map Project Folder** *(once per project)*: Click **Scan Chats** → **Browse...** to your local project folder → **Create Junction Mapping**.

## Build from Source

Run `build.ps1` in PowerShell, or compile directly with the built-in .NET Framework compiler:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:"AntigravityChatMigrator.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.VisualBasic.dll "Program.cs"
```

## Changelog

See [CHANGELOG.md](CHANGELOG.md) or [GitHub Releases](https://github.com/cruzertkid/antigravity-chat-migrator/releases) for version history.

## Support

If you find this tool helpful, you can support its development via [Saweria](https://saweria.co/ekahary).

## License

MIT License — see [LICENSE](LICENSE).
