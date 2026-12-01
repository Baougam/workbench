# Workbench – Privacy Policy

_Last updated: 1 December 2026_

Workbench is a desktop app for Windows and macOS with an optional browser extension ("Download with Workbench").

## What the extension does

When you right-click a link, image, video or audio file and choose **Download with Workbench › For a day** (or another time), the extension:

1. asks your browser to download the file as usual, and
2. tells the Workbench app on your own computer the file's local path and the time you picked.

This message goes directly from your browser to the Workbench app on the same computer (Chrome "native messaging"). It never leaves your computer.

## What we collect

Nothing. The extension and the app:

- do not collect, store or send personal data, browsing history, page content or file contents,
- do not use analytics, tracking, cookies or advertising,
- do not contact any server of ours.

The only network request the Workbench app makes on its own is a check for a newer version (a small text file on GitHub), at most once a day. It sends no data about you.

## Permissions

| Permission | Why |
|---|---|
| `contextMenus` | adds "Download with Workbench" to the right-click menu |
| `downloads` | starts the download you chose and reads where the browser saved it |
| `nativeMessaging` | passes the file path and chosen time to the Workbench app on your computer |
| `storage` | remembers, for the current browser session only, which download belongs to which time |

## Contact

Questions: open an issue at https://github.com/Baougam/workbench/issues
