# Contributing to TurboKey

Thanks for helping! TurboKey is licensed under the [GNU GPL v3.0 or later](LICENSE); by contributing you agree your contribution is released under the same license. New source files should start with the same copyright and `SPDX-License-Identifier: GPL-3.0-or-later` header as the existing ones.

## Reporting bugs and ideas

Open an [issue](https://github.com/jadekitten/TurboKey/issues) and include:

- What you did, what you expected, and what happened.
- TurboKey version (Help page header) and Windows version.
- The game or app involved, and whether it or TurboKey runs as administrator.
- For controllers: the pad, its driver (e.g. DsHidMini, DS4Windows) and what the status bar shows.
- Your `%APPDATA%\TurboKey\settings.json` if it's relevant (it contains only your TurboKey setup).

## Making changes

1. Fork the repository and create a branch.
2. Build with the .NET 8 SDK: `dotnet build -c Release`.
3. Read [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for how the engine, threads and UI fit together.
4. Keep the hook callback fast and allocation-light — it runs for every key and mouse event on the system.
5. If you change behaviour, update **both** the README and the in-app help (`HelpContent.cs`), and any tooltip text that describes it.
6. Run through the manual test checklist in docs/DEVELOPMENT.md for the areas you touched.
7. Open a pull request describing what changed and how you tested it.

## Scope

TurboKey is for accessibility and convenience. Changes meant to evade anti-cheat or hide TurboKey from games won't be accepted.
