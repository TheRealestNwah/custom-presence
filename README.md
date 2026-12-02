# Custom Presence

A [BetterDiscord](https://betterdiscord.app) plugin that shows what you're really doing on your Discord profile:

- **Any program as a game or other activity.** Open Prism Launcher and your profile says *Playing Minecraft*. Link to a game Discord already knows for its real name and icon.
- **Watching:** YouTube and Twitch (in Firefox or Waterfox), Plex (desktop app).
- **Listening:** YouTube Music (in Firefox or Waterfox), Plexamp, and a switch for Discord's own Spotify activity.
- **Every integration has its own toggle**, and **Pause All** (in the channel header, next to pins and the member list) hides everything at once. Right-click it to open the plugin settings.

Several activities can show at once. Paused videos and songs disappear straight away.

### Tested so far

| Feature | Status |
| --- | --- |
| YouTube | ✅ Tested and working: video title, channel (including videos with several uploaders), thumbnail, progress bar, clickable title and channel, and "show my channel" mode (with your channel's current name and avatar) |
| Pause All button | ✅ Tested and working, including right-click to open the settings |
| Programs as games (Mappings) | ✅ Tested and working |
| YouTube Music | ✅ Tested and working: the member list shows the artist, and it keeps showing while you browse other pages |
| Twitch | ✅ Tested and working: streamer, category, and time since the stream went live |
| Plex | ✅ Tested and working, including the progress bar |
| Plexamp | ✅ Tested and working |
| Spotify switch | ✅ Tested and working |
| Update notice | Not tested yet: it can only show once a newer release exists |
| Setup (`CustomPresence-Setup.exe`) | ✅ Tested and working: installs the plugin. The browser extension and helper haven't been checked through the setup yet |

> Windows only. Using BetterDiscord (any client mod) is against Discord's Terms of Service. Use it at your own risk.
> See [AI disclosure](#ai-disclosure).

## What you need

- Discord with [BetterDiscord](https://betterdiscord.app) installed
- Firefox or Waterfox, for YouTube, YouTube Music and Twitch
- A Plex account, for Plex and Plexamp

Nothing else: the setup has everything in it (no Node.js or other runtime to install).

## Install

1. Download **[CustomPresence-Setup.exe](https://github.com/TheRealestNwah/custom-presence/releases/latest/download/CustomPresence-Setup.exe)** and double-click it.
2. Windows may say "Windows protected your PC", because the setup isn't code-signed (that costs money every year). Click **More info**, then **Run anyway**.
3. Click **Yes, install**. Setup puts the plugin in BetterDiscord's plugins folder and installs the browser helper. Nothing needs admin rights, and nothing else needs installing.
4. For YouTube, YouTube Music and Twitch: click **Add to Firefox** (or Waterfox) on the last screen, click **Add** in the browser, then restart the browser. Skip this if you only use Plex, Plexamp or programs as games.
5. In Discord: User Settings → Plugins, turn on **CustomPresence** and open its settings.

To update, run the new version's setup the same way. To uninstall, use Windows' **Installed apps** (or run setup again and click **Uninstall**). Your plugin settings are kept.

<details>
<summary>Installing by hand instead</summary>

The [release](https://github.com/TheRealestNwah/custom-presence/releases/latest) also has the two pieces on their own:

- `CustomPresence.plugin.js`: copy it into BetterDiscord's plugins folder (Discord → User Settings → Plugins → **Open Plugins Folder**). This is all Plex, Plexamp, programs as games and the Spotify switch need.
- `custom-presence.xpi`: drag it onto the browser's add-ons page (Ctrl+Shift+A) and click **Add**. It's signed by Mozilla, so it works in regular Firefox too. It needs the browser helper, which only the setup installs.
</details>

### Pictures for custom activities (optional)

Discord only shows a picture for an activity that belongs to a Discord application. Activities linked to a Known Game use that game's picture. For everything else:

1. Go to the [Discord developer portal](https://discord.com/developers/applications) and click **New Application**. Name it anything.
2. Copy its **Application ID** into the plugin's "Discord Application ID for images" setting.

## Show a program as a game (Mappings)

1. In Discord: User Settings → **Registered Games** → **Add it!** and pick the program (e.g. Prism Launcher).
2. In the plugin settings, **Add Mapping**. Type the program's exe name (`prismlauncher.exe`, suggestions appear as you type).
3. Search for a Known Game (e.g. *Minecraft*) to use its name and icon, or type your own name and paste an image URL.
4. Pick the activity type (Playing, Watching, Listening, Streaming or Competing) and optional detail lines.

While the program runs, the Mapping's activity replaces the one Discord would normally show for it.

## YouTube, YouTube Music and Twitch (Firefox or Waterfox)

The browser part has two pieces: a small browser extension that reads what your tabs are playing, and a helper (installed by the setup, in `%LOCALAPPDATA%\CustomPresence`) that the browser starts to pass that on to Discord. Private windows are always ignored.

Once the extension is added and the browser restarted, the plugin settings show **Browser helper: connected** while a YouTube or Twitch tab is open.

## Plex and Plexamp

1. In the plugin settings, click **Sign in with Plex** and approve it in the browser page that opens.
2. The plugin finds your server (local network first).
3. Start playing something in Plex or Plexamp on this PC, then tick that player under **This PC**. Playback on other devices (your phone, the TV) is never shown.

## Updates

Once a day the plugin asks GitHub for the latest release. When there's a newer version, a notice at the top of Discord links to its download page. **Download** gets the new setup; run it to update. It never installs anything by itself. Turn it off with **Check for updates** in the plugin settings.

## Troubleshooting

| Problem | Fix |
| --- | --- |
| A Mapping does nothing | The program must be in Registered Games and the exe name must match (case doesn't matter). |
| No picture on a custom activity | Set the Discord Application ID (see above), or link a Known Game. |
| Browser helper: not running | Run the setup again, check the extension is added in the browser, restart the browser. |
| Plex shows nothing | Tick the player under This PC, and check the Plex integration is on. |
| Pause button missing | Discord changed its layout; Pause All is still in the plugin settings. Please open an issue. |

## Development

Only for building it yourself. Using the plugin doesn't need any of this. Building needs [Node.js](https://nodejs.org) 20 or newer, on Windows (the setup is built with the C# compiler that comes with Windows).

```powershell
git clone https://github.com/TheRealestNwah/custom-presence.git
cd custom-presence
npm ci
npm run check   # typecheck, lint, tests
npm run package # builds everything, including dist\CustomPresence-Setup.exe
```

An extension you build yourself isn't signed, so Firefox won't keep it installed. Either load it as a temporary add-on (`about:debugging#/runtime/this-firefox` → **Load Temporary Add-on** → `dist\extension\manifest.json`, gone when the browser restarts), or in `about:config` set `xpinstall.signatures.required` to `false` (Waterfox, Firefox Developer Edition, Nightly and ESR only).

See [CLAUDE.md](CLAUDE.md) for the layout, and [docs/design.md](docs/design.md) for the design. Not affiliated with Discord, Plex, Google or Twitch.

## AI disclosure

This project was built with [Claude Code](https://claude.com/claude-code), Anthropic's
AI coding assistant. Claude wrote the code, tests and documentation. The
maintainer ([@TheRealestNwah](https://github.com/TheRealestNwah)) decided what
it should do, tested it, and made the release decisions. Commits written with
Claude carry a `Co-Authored-By: Claude` trailer, so the git history shows which
changes were AI-written.

## Support

Everything on my GitHub is free of charge and open source. If you find it
useful and want to leave a tip or buy me a coffee, you can do that at
[ko-fi.com/morrowheat23](https://ko-fi.com/morrowheat23). It's appreciated,
never expected.

## License

MIT. See [LICENSE](LICENSE).
