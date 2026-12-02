# custom-presence

BetterDiscord plugin that shows any program as a Discord activity, plus YouTube, YouTube Music, Twitch, Plex and Plexamp presence, each toggleable. Vocabulary is in [GLOSSARY.md](GLOSSARY.md); the design is in [docs/design.md](docs/design.md); decisions are in [docs/adr/](docs/adr/).

## Commands

- `npm ci`: install
- `npm run check`: typecheck + lint + tests (what CI runs, plus `npm run package`)
- `npm run build`: writes `dist/CustomPresence.plugin.js`, `dist/extension/`, `dist/helper/`
- `npm run package`: build, then `dist/custom-presence.xpi` and `dist/CustomPresence-<version>.zip` (plugin, xpi, `helper/`, and `install.txt` filled in from `scripts/install.txt`). The zip is the one release asset.
- `npm test`: vitest, tests live in `tests/`
- `npm run lint:extension`: `web-ext lint` on `dist/extension` (build first; CI runs it after package)
- `npm run sign`: build, then get the extension signed by Mozilla (unlisted) into `signed/custom-presence-<version>.xpi`, which `npm run package` puts in the zip instead of the unsigned one. Needs `WEB_EXT_API_KEY` and `WEB_EXT_API_SECRET` in the environment.

## Layout

- `src/core/`: pure logic, no Discord/browser/Node APIs. Everything testable lives here (activity building, Plex parsing, tab parsing, native-messaging framing, Known Game search, settings, update check).
- `src/plugin/`: the BetterDiscord plugin. Talks to Discord through `discord.ts` (Flux dispatcher, stores, `fetchAssetIds`) and `bdapi.d.ts` (minimal typings for the `BdApi` global).
- `src/extension/`: Waterfox (Firefox MV2) extension. `content.ts` reads the page, `background.ts` relays to the helper.
- `src/helper/`: native-messaging host (Node) that serves `GET http://127.0.0.1:47823/playback`, plus `install.ps1`.
- `scripts/build.mjs`: esbuild bundles for all three.

## Gotchas

- The repo is `"type": "module"`, so the helper is built as `helper.cjs`. Don't rename it to `.js`.
- The plugin bundle is CommonJS with a `module.exports = module.exports.default` footer; BetterDiscord needs that and the `/** @name ... */` banner.
- BetterDiscord has no Node access: no `child_process`/`net`. Use `BdApi.Net.fetch` (no CORS) for HTTP, including localhost.
- Activities are set with `LOCAL_ACTIVITY_UPDATE` per socket id (`custom-presence:*`). Discord drops an activity with no application id, so it falls back to `"0"` (or `customAppId`); a URL becomes an asset via `fetchAssetIds`, which works with `"0"` too. `details_url`, `state_url` and `assets.large_url` make the lines and image clickable.
- Discord internals (store names, the header toolbar selector in `pauseButton.ts`, `fetchAssetIds`) can change with Discord updates. When something breaks after an update, look there first.
- Program detection uses Discord's Registered Games (`RunningGameStore`), not process scanning.
- The extension id `custom-presence@therealestnwah` must match `allowed_extensions` in `install.ps1`, and the host name `custom_presence_helper` must match in `background.ts` and `install.ps1`.
- Don't run `install.ps1` from the Claude desktop app's shell, even with the sandbox off. The app is a packaged (MSIX) app, so its writes to HKCU and `%LOCALAPPDATA%` go to a private copy that Waterfox can't see: Waterfox then reports "No such native application". Ask the user to run it from their own PowerShell window.
- The version lives in `package.json`; the build puts it in the plugin banner and `X-Plex-Version` (`__VERSION__`). `src/extension/manifest.json` must stay purely numeric (Firefox rejects `-alpha`), so bump it by hand.
- Signing: Mozilla signs each version only once, so bump the version (both files) before `npm run sign`, and sign before `npm run package` for a release. The API keys are the maintainer's: never ask for them, store them, or put them in a file; the maintainer runs `npm run sign` in their own terminal. `signed/` is gitignored.
- The manifest's `data_collection_permissions` says `none`: tab data only goes to the helper on 127.0.0.1. If the extension ever sends data anywhere else, that must change.
- Nothing here can be exercised in CI against real Discord or Waterfox; core logic is unit-tested, the rest needs a manual check.
