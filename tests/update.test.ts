import { describe, expect, it } from "vitest";
import { isNewer, parseLatestRelease, UPDATE_CHECK_EVERY_MS, updateCheckDue } from "../src/core/update";

describe("isNewer", () => {
  it("compares major, minor and patch as numbers", () => {
    expect(isNewer("1.0.1", "1.0.0")).toBe(true);
    expect(isNewer("1.10.0", "1.9.0")).toBe(true);
    expect(isNewer("2.0.0", "1.99.99")).toBe(true);
    expect(isNewer("v1.1.0", "1.0.0")).toBe(true);
    expect(isNewer("1.0.0", "1.0.0")).toBe(false);
    expect(isNewer("1.0.0", "1.0.1")).toBe(false);
  });

  it("treats a release as newer than its own pre-release, never the other way", () => {
    expect(isNewer("1.0.0", "1.0.0-alpha")).toBe(true);
    expect(isNewer("1.0.0-beta", "1.0.0")).toBe(false);
    expect(isNewer("0.4.0", "1.0.0-alpha")).toBe(false);
  });

  it("ignores versions it can't read", () => {
    expect(isNewer("latest", "1.0.0")).toBe(false);
    expect(isNewer("1.1", "1.0.0")).toBe(false);
    expect(isNewer("1.1.0", "dev")).toBe(false);
  });
});

describe("parseLatestRelease", () => {
  const release = { tag_name: "v1.1.0", html_url: "https://github.com/TheRealestNwah/custom-presence/releases/tag/v1.1.0", draft: false, prerelease: false };

  it("reads the version and release page", () => {
    expect(parseLatestRelease(release)).toEqual({ version: "1.1.0", url: release.html_url });
  });

  it("links straight to the setup exe when the release has one", () => {
    const exe = "https://github.com/TheRealestNwah/custom-presence/releases/download/v1.1.0/CustomPresence-Setup.exe";
    const assets = [{ name: "CustomPresence.plugin.js", browser_download_url: "https://github.com/TheRealestNwah/custom-presence/releases/download/v1.1.0/CustomPresence.plugin.js" }, { name: "CustomPresence-Setup.exe", browser_download_url: exe }];
    expect(parseLatestRelease({ ...release, assets })?.url).toBe(exe);
    expect(parseLatestRelease({ ...release, assets: [{ name: "CustomPresence-Setup.exe", browser_download_url: "https://evil.example/x.exe" }] })?.url).toBe(release.html_url);
  });

  it("only links to this repo's releases", () => {
    expect(parseLatestRelease({ ...release, html_url: "https://evil.example/download" })?.url).toBe("https://github.com/TheRealestNwah/custom-presence/releases/latest");
  });

  it("skips drafts, pre-releases, odd tags and error responses", () => {
    expect(parseLatestRelease({ ...release, draft: true })).toBeNull();
    expect(parseLatestRelease({ ...release, prerelease: true })).toBeNull();
    expect(parseLatestRelease({ ...release, tag_name: "nightly" })).toBeNull();
    expect(parseLatestRelease({ message: "Not Found" })).toBeNull();
    expect(parseLatestRelease(null)).toBeNull();
  });
});

describe("updateCheckDue", () => {
  const now = 1_000_000_000_000;
  it("checks once a day", () => {
    expect(updateCheckDue(undefined, now)).toBe(true);
    expect(updateCheckDue(now - 60_000, now)).toBe(false);
    expect(updateCheckDue(now - UPDATE_CHECK_EVERY_MS, now)).toBe(true);
  });

  it("checks again if the clock went backwards", () => {
    expect(updateCheckDue(now + 60_000, now)).toBe(true);
  });
});
