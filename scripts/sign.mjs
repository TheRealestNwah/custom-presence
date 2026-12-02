// Gets the extension signed by Mozilla (unlisted: signed for self-distribution, not on the add-ons
// site) so it installs in regular Firefox and stays installed. Run `npm run sign` once per version:
// Mozilla won't sign the same version twice.
//
// Needs your addons.mozilla.org API keys (https://addons.mozilla.org/developers/addon/api/key/)
// in the environment as WEB_EXT_API_KEY and WEB_EXT_API_SECRET.
//
// Writes signed/custom-presence-<version>.xpi, which `npm run package` then puts in the release zip.
import { execFileSync } from "node:child_process";
import { mkdir, readdir, rename, rm } from "node:fs/promises";
import { readFileSync } from "node:fs";

const pkg = JSON.parse(readFileSync("package.json", "utf8"));
const manifest = JSON.parse(readFileSync("src/extension/manifest.json", "utf8"));
if (manifest.version !== pkg.version) {
  console.error(`src/extension/manifest.json is ${manifest.version} but package.json is ${pkg.version}. Bump the manifest first.`);
  process.exit(1);
}
if (!process.env.WEB_EXT_API_KEY || !process.env.WEB_EXT_API_SECRET) {
  console.error("Set WEB_EXT_API_KEY and WEB_EXT_API_SECRET (from https://addons.mozilla.org/developers/addon/api/key/) first.");
  process.exit(1);
}
const dirty = execFileSync("git", ["status", "--porcelain"], { encoding: "utf8" }).trim();
if (dirty) console.warn("Warning: uncommitted changes. The source uploaded to Mozilla is the last commit, not your working tree.");

const out = "signed";
const tmp = `${out}/tmp`;
await rm(tmp, { recursive: true, force: true });
await mkdir(tmp, { recursive: true });

// The extension is bundled by esbuild, so Mozilla gets the source it was built from.
const source = `${tmp}/source.zip`;
execFileSync("git", ["archive", "--format=zip", "-o", source, "HEAD"], { stdio: "inherit" });

execFileSync(
  process.execPath,
  [
    "node_modules/web-ext/bin/web-ext.js",
    "sign",
    "--channel=unlisted",
    "--source-dir=dist/extension",
    `--artifacts-dir=${tmp}`,
    `--upload-source-code=${source}`,
  ],
  { stdio: "inherit" },
);

const signed = (await readdir(tmp)).find((f) => f.endsWith(".xpi"));
if (!signed) {
  console.error("web-ext finished but no signed .xpi was downloaded. Check the add-on's status on addons.mozilla.org.");
  process.exit(1);
}
const dest = `${out}/custom-presence-${pkg.version}.xpi`;
await rename(`${tmp}/${signed}`, dest);
await rm(tmp, { recursive: true, force: true });
console.log(`wrote ${dest}`);
