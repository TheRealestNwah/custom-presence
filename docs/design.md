# custom-presence: design summary

Agreed 2026-11-27. Terms are defined in [GLOSSARY.md](../GLOSSARY.md); the browser architecture is explained in [ADR 0001](adr/0001-browser-extension-plus-helper.md).

## Scope

- Personal use first, public GitHub repo (`custom-presence`), publishable later.
- Windows only. Using BetterDiscord breaks Discord's ToS, and linking to Known Games adds a little risk.

## Pieces

| Piece | Job |
|---|---|
| **BetterDiscord plugin** (TypeScript, bundled to `.plugin.js`) | Settings UI, Mappings, Plex/Plexamp polling, Spotify toggle, publishing Activities |
| **Browser extension** (Firefox MV2 WebExtension, signed by Mozilla as unlisted; Firefox, Waterfox and other Firefox-based browsers) | Reads YouTube / YouTube Music / Twitch tabs, ignoring private windows |
| **Helper** (native-messaging host) | Started by the browser; relays tab playback to the plugin over localhost. The same exe as the setup, which registers it ([ADR 0002](adr/0002-setup-exe-in-csharp.md)). |

## Mappings

- Detection uses Discord's Registered Games. The user adds a Program there once (e.g. Prism Launcher).
- A Mapping has: Program, Activity Type, display name, optional details/state lines, and either a linked Known Game (search box over Discord's game list) or a pasted image URL.
- A Mapping replaces Discord's own Activity for its Program.

## Integrations (each toggleable)

| Integration | Activity | Line 1 | Line 2 | Button |
|---|---|---|---|---|
| YouTube | Watching YouTube | video title | channel | Watch |
| YouTube Music | Listening to *artist* | song | artist | — |
| Twitch | Watching Twitch | streamer | category/game | Watch stream |
| Plex | Watching *show/movie* (hides Discord's own "Playing Plex") | S2E5 · episode title | — | — |
| Plexamp | Listening to *artist* | track | artist — album | — |
| Spotify | Discord's native connection; plugin only toggles it | | | |

- Every Activity shows a progress bar when the length is known (YouTube, YouTube Music, Plex, Plexamp), otherwise elapsed time.
- Plex/Plexamp: "Sign in with Plex" PIN flow; server is the NAS on the LAN; only devices ticked as **This PC** count.
- Artwork: Plex's public artwork links where available, otherwise the Plex logo (Plexamp has no public logo, so it uses Plex's too). YouTube/Twitch thumbnails are public.
- Paused playback hides its Activity immediately.

## Showing Activities

- All active Activities show at once. Primary Activity order is Playing > Watching > Listening.
- **Pause All** sits in the channel header toolbar (next to pins and the member list) and in plugin settings. Right-clicking the button opens the settings panel in a modal.
- Updates only when something changes, re-sent after Discord reconnects.

## Updates

- Not in the BetterDiscord store: its guidelines don't accept AI-written plugins. Releases are on GitHub.
- Once a day (toggle, on by default) the plugin reads GitHub's latest release and shows a notice when it's newer; its Download button gets that release's `CustomPresence-Setup.exe`. Nothing installs automatically.

## Repo conventions

- TypeScript, typecheck + lint + tests in CI as required checks on `main`.
- `CLAUDE.md` with build/test details, `AGENTS.md` pointing to it, README with AI disclosure + Support sections once public.
