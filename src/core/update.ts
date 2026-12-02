/** GitHub's latest published release (drafts and pre-releases are never "latest"). */
export const LATEST_RELEASE_API = "https://api.github.com/repos/TheRealestNwah/custom-presence/releases/latest";
const RELEASES_PAGE = "https://github.com/TheRealestNwah/custom-presence/releases/";
/** The installer asset; the notice downloads it directly when a release has one. */
export const SETUP_ASSET = "CustomPresence-Setup.exe";

/** Ask GitHub at most this often. */
export const UPDATE_CHECK_EVERY_MS = 24 * 60 * 60 * 1000;

export interface Release {
  version: string;
  /** The setup exe's download link, or the release page if the release has no setup exe. */
  url: string;
}

/** "v1.2.3" or "1.2.3-alpha" → [1, 2, 3] plus whether it's a pre-release; anything else → null. */
function parse(v: string): { nums: number[]; pre: boolean } | null {
  const m = /^v?(\d+)\.(\d+)\.(\d+)(-[0-9A-Za-z.-]+)?$/.exec(v.trim());
  if (!m) return null;
  return { nums: [Number(m[1]), Number(m[2]), Number(m[3])], pre: m[4] !== undefined };
}

/** Is `latest` a newer version than `current`? A release beats a pre-release of the same number. */
export function isNewer(latest: string, current: string): boolean {
  const a = parse(latest);
  const b = parse(current);
  if (!a || !b) return false;
  for (let i = 0; i < 3; i++) if (a.nums[i] !== b.nums[i]) return a.nums[i]! > b.nums[i]!;
  return !a.pre && b.pre;
}

/** Read GitHub's /releases/latest response. Links must stay on this repo's releases. */
export function parseLatestRelease(json: unknown): Release | null {
  if (!json || typeof json !== "object") return null;
  const r = json as { tag_name?: unknown; html_url?: unknown; draft?: unknown; prerelease?: unknown; assets?: unknown };
  if (r.draft || r.prerelease || typeof r.tag_name !== "string" || !parse(r.tag_name)) return null;
  const assets = Array.isArray(r.assets) ? (r.assets as { name?: unknown; browser_download_url?: unknown }[]) : [];
  const setup = assets.find((a) => a?.name === SETUP_ASSET)?.browser_download_url;
  const page = typeof r.html_url === "string" && r.html_url.startsWith(RELEASES_PAGE) ? r.html_url : `${RELEASES_PAGE}latest`;
  const url = typeof setup === "string" && setup.startsWith(`${RELEASES_PAGE}download/`) ? setup : page;
  return { version: r.tag_name.replace(/^v/, ""), url };
}

/** Time for another check? A last-check time in the future (clock changed) counts as due. */
export function updateCheckDue(lastCheck: number | undefined, now: number): boolean {
  return typeof lastCheck !== "number" || lastCheck > now || now - lastCheck >= UPDATE_CHECK_EVERY_MS;
}
