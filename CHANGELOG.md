# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.1.0] - 2026-12-08

### Added
- **Source Column & Filter:** Added a `Source` column (`IDE` vs `Agentic App`) and a `Source` dropdown filter in the **Export Chats** tab, automatically detected from `Active Document:` metadata in `transcript.jsonl`.

### Changed
- Clarified in `README.md` that both **Antigravity Agentic App** and **Antigravity IDE** are supported.

## [1.0.0] - 2026-12-08

### Added
- Initial public release of **Antigravity Chat Migrator (Portable)**.
- Selective `.zip` (v2) export with **Origin Device** filter, **Title / UUID** search, and sortable columns.
- Safe merge import using SHA-256 verification (`manifest.txt` & `migrator_sync.txt`) with automatic backups (keeps 3 latest sets).
- Controlled `conversation_summaries.db` index rebuild with **Restore Index Backup**.
- Graceful `Antigravity` / `language_server` process closing before file operations.
- Recycle Bin deletion for removed conversations.
- Windows Directory Junction (`mklink /J`) project folder mapping from `transcript.jsonl`.
- GitHub Actions auto-compile & release workflow (`AntigravityChatMigrator.exe` + `SHA256SUMS.txt`).
- GitHub Sponsors / Saweria funding configuration (`.github/FUNDING.yml`).

[1.1.0]: https://github.com/cruzertkid/antigravity-chat-migrator/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/cruzertkid/antigravity-chat-migrator/releases/tag/v1.0.0
