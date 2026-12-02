// Builds dist/CustomPresence-Setup.exe from src/setup/*.cs with the C# compiler that ships with
// Windows (.NET Framework 4, C# 5), with the plugin and the extension embedded.
// Needs dist/CustomPresence.plugin.js and dist/custom-presence.xpi: `npm run package` runs it.
import { execFileSync } from "node:child_process";
import { existsSync } from "node:fs";
import { mkdir, readdir, readFile, rm, writeFile } from "node:fs/promises";
import { join } from "node:path";

const pkg = JSON.parse(await readFile("package.json", "utf8"));
const csc = join(process.env.WINDIR ?? "C:\\Windows", "Microsoft.NET", "Framework64", "v4.0.30319", "csc.exe");
if (process.platform !== "win32" || !existsSync(csc)) {
  console.error("Building the setup needs Windows (it uses the C# compiler in .NET Framework 4).");
  process.exit(1);
}

const tmp = "dist/setup-build";
await rm(tmp, { recursive: true, force: true });
await mkdir(tmp, { recursive: true });
await writeFile(
  `${tmp}/BuildInfo.cs`,
  `using System.Reflection;
[assembly: AssemblyTitle("Custom Presence setup")]
[assembly: AssemblyProduct("Custom Presence")]
[assembly: AssemblyCompany("TheRealestNwah")]
[assembly: AssemblyVersion("${pkg.version.replace(/-.*/, "")}.0")]
[assembly: AssemblyInformationalVersion("${pkg.version}")]
namespace CustomPresence { static class BuildInfo { public const string Version = "${pkg.version}"; } }
`,
);

const sources = (await readdir("src/setup")).filter((f) => f.endsWith(".cs")).map((f) => `src/setup/${f}`);
const out = "dist/CustomPresence-Setup.exe";
// csc reads "/" as the start of an option, even inside a path.
const w = (path) => path.replaceAll("/", "\\");
execFileSync(
  csc,
  [
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/warnaserror+",
    `/out:${w(out)}`,
    `/win32manifest:${w("src/setup/app.manifest")}`,
    "/r:System.Web.Extensions.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    `/resource:${w("dist/CustomPresence.plugin.js")},CustomPresence.plugin.js`,
    `/resource:${w("dist/custom-presence.xpi")},custom-presence.xpi`,
    w(`${tmp}/BuildInfo.cs`),
    ...sources.map(w),
  ],
  { stdio: "inherit" },
);
await rm(tmp, { recursive: true, force: true });
console.log(`wrote ${out}`);
