// Packages a build for a GitHub release (run `npm run build` first; `npm run package` does both).
// The release assets, all in dist/:
//   CustomPresence-Setup.exe     the installer, with the plugin and extension inside (what most people want)
//   CustomPresence.plugin.js     the plugin on its own (from `npm run build`)
//   custom-presence.xpi          the extension on its own: Mozilla-signed if `npm run sign` made
//                                signed/custom-presence-<version>.xpi, else unsigned
import { zipSync } from "fflate";
import { execFileSync } from "node:child_process";
import { existsSync } from "node:fs";
import { readdir, readFile, writeFile } from "node:fs/promises";

const pkg = JSON.parse(await readFile("package.json", "utf8"));

/** Every file under dir, keyed by its path relative to dir (forward slashes, as zips expect). */
async function filesIn(dir) {
  const out = {};
  for (const entry of await readdir(dir, { recursive: true, withFileTypes: true })) {
    if (!entry.isFile()) continue;
    const full = `${entry.parentPath}/${entry.name}`.replaceAll("\\", "/");
    out[full.slice(dir.length + 1)] = await readFile(full);
  }
  return out;
}

const signedXpi = `signed/custom-presence-${pkg.version}.xpi`;
const xpi = existsSync(signedXpi) ? await readFile(signedXpi) : zipSync(await filesIn("dist/extension"));
console.log(existsSync(signedXpi) ? `using ${signedXpi}` : "extension is unsigned (run `npm run sign` to sign it)");
await writeFile("dist/custom-presence.xpi", xpi);
console.log("wrote dist/custom-presence.xpi");

execFileSync(process.execPath, ["scripts/build-setup.mjs"], { stdio: "inherit" });
