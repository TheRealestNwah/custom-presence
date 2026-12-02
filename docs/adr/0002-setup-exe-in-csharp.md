# One setup exe, written in C# for .NET Framework 4, installs everything and is the helper

Before 1.0 the helper was a Node script with a PowerShell installer: users had to install Node.js, then run `powershell -ExecutionPolicy Bypass -File install.ps1`, plus copy the plugin and drag in the extension by hand. Since the plugin can't be in the BetterDiscord store (it doesn't take AI-built plugins), people already download it from GitHub, so the install had to get simpler. We replaced all of it with one `CustomPresence-Setup.exe`: double-clicked it shows a welcome screen and installs the plugin, itself as the helper, and opens the extension in Firefox or Waterfox; started by the browser it is the helper.

It's C# 5 against .NET Framework 4 because Windows 10 and 11 ship both the runtime and the compiler (`csc.exe`), so neither users nor the maintainer install anything, and the exe is under 100 KB with the plugin and extension inside. Go would have been similar for users but needs a Go toolchain to build; bundling Node into an exe makes it about 80 MB.

## Consequences

- The exe isn't code-signed, so SmartScreen shows "Windows protected your PC" (More info → Run anyway). Signing would remove that but costs money every year.
- The helper's protocol code is C#, tested by running the built exe (`tests/helper.test.ts`), so CI runs on Windows.
- Building the release needs Windows.
