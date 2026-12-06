# custom-presence

BetterDiscord plugin that shows any program as a Discord activity, plus YouTube, YouTube Music, Twitch, Plex and Plexamp presence, each toggleable. Vocabulary is in [GLOSSARY.md](GLOSSARY.md); the design is in [docs/design.md](docs/design.md); decisions are in [docs/adr/](docs/adr/).

## Commands

- `npm ci`: install
- `npm run check`: typecheck + lint + tests (what CI runs, plus `npm run package`)
- `npm run build`: writes `dist/CustomPresence.plugin.js` and `dist/extension/`
- `npm run package`: build, then `dist/custom-presence.xpi` and `dist/CustomPresence-Setup.exe` (`scripts/build-setup.mjs`, Windows only). Release assets: `CustomPresence-Setup.exe` (keep that exact name: the README and update notice link to `releases/latest/download/CustomPresence-Setup.exe`), plus `CustomPresence.plugin.js` and `custom-presence.xpi` for installing by hand.
- `npm test` includes `tests/helper.test.ts`, which runs the built exe as the helper; it skips locally if you haven't run `npm run package`, and CI runs package first.
- `npm test`: vitest, tests live in `tests/`
- `npm run lint:extension`: `web-ext lint` on `dist/extension` (build first; CI runs it after package)
- `npm run sign`: build, then get the extension signed by Mozilla (unlisted) into `signed/custom-presence-<version>.xpi`, which `npm run package` puts in the zip instead of the unsigned one. Needs `WEB_EXT_API_KEY` and `WEB_EXT_API_SECRET` in the environment.

## Layout

- `src/core/`: pure logic, no Discord/browser/Node APIs. Everything testable lives here (activity building, Plex parsing, tab parsing, native-messaging framing, Known Game search, settings, update check).
- `src/plugin/`: the BetterDiscord plugin. Talks to Discord through `discord.ts` (Flux dispatcher, stores, `fetchAssetIds`) and `bdapi.d.ts` (minimal typings for the `BdApi` global).
- `src/extension/`: Waterfox (Firefox MV2) extension. `content.ts` reads the page, `background.ts` relays to the helper.
- `src/setup/`: `CustomPresence-Setup.exe`, in C# 5 (.NET Framework 4, built with the `csc.exe` that ships with Windows, so nothing extra to install). Double-clicked it's the installer (`SetupForm.cs`, `Installer.cs`); started by the browser with the extension id as an argument it's the native-messaging helper that serves `GET http://127.0.0.1:47823/playback` (`Helper.cs`). The plugin and xpi are embedded as resources.
- `scripts/build.mjs`: esbuild bundles for the plugin and extension. `scripts/build-setup.mjs`: the exe.

## Gotchas

- The setup is C# 5: no `$""` strings, `?.`, `=>` members or `nameof`. `csc` treats `/` as an option even inside a path, so `build-setup.mjs` passes backslash paths. `app.manifest` must keep `asInvoker`, or Windows asks for admin because the name contains "Setup".
- Setup writes only under the current user: `%LOCALAPPDATA%\CustomPresence` (exe, xpi, host manifest), `%APPDATA%\BetterDiscord\plugins`, and HKCU keys (Mozilla and Waterfox native-messaging hosts, and the Installed apps entry). It stops a running helper before replacing it; the extension reconnects on its own.
- The plugin bundle is CommonJS with a `module.exports = module.exports.default` footer; BetterDiscord needs that and the `/** @name ... */` banner.
- BetterDiscord has no Node access: no `child_process`/`net`. Use `BdApi.Net.fetch` (no CORS) for HTTP, including localhost.
- Activities are set with `LOCAL_ACTIVITY_UPDATE` per socket id (`custom-presence:*`). Discord drops an activity with no application id, so it falls back to `"0"` (or `customAppId`); a URL becomes an asset via `fetchAssetIds`, which works with `"0"` too. `details_url`, `state_url` and `assets.large_url` make the lines and image clickable.
- Discord internals (store names, the header toolbar selector in `pauseButton.ts`, `fetchAssetIds`) can change with Discord updates. When something breaks after an update, look there first.
- YouTube videos show only when the player's own data (`getPlayerResponse()` on `#movie_player` / `#shorts-player`, reached through `wrappedJSObject` in `content.ts`) says they're public. Private, unlisted and anything unknown stay hidden, so if YouTube renames those players or fields, YouTube presence goes quiet rather than leaking. Look there first if it stops showing.
- Program detection uses Discord's Registered Games (`RunningGameStore`), not process scanning.
- The extension id `custom-presence@therealestnwah` must match `ExtensionId` in `src/setup/Setup.cs`, and the host name `custom_presence_helper` must match in `background.ts` and `Installer.cs`.
- Don't run the setup's install from the Claude desktop app's shell, even with the sandbox off. The app is a packaged (MSIX) app, so its writes to HKCU and `%LOCALAPPDATA%` go to a private copy that Waterfox can't see: Waterfox then reports "No such native application". Ask the user to double-click `dist\CustomPresence-Setup.exe` themselves. Rendering the forms with `DrawToBitmap` (load the exe with reflection in Windows PowerShell) is a safe way to check the screens.
- The version lives in `package.json`; the build puts it in the plugin banner and `X-Plex-Version` (`__VERSION__`). `src/extension/manifest.json` must stay purely numeric (Firefox rejects `-alpha`), so bump it by hand.
- Signing: Mozilla signs each version only once, so bump the version (both files) before `npm run sign`, and sign before `npm run package` for a release. The API keys are the maintainer's: never ask for them, store them, or put them in a file; the maintainer runs `npm run sign` in their own terminal. `signed/` is gitignored.
- The manifest's `data_collection_permissions` says `none`: tab data only goes to the helper on 127.0.0.1. If the extension ever sends data anywhere else, that must change.
- Nothing here can be exercised in CI against real Discord or Waterfox; core logic is unit-tested, the rest needs a manual check.
