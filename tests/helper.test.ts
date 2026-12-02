// Runs the built helper (dist/CustomPresence-Setup.exe in helper mode) the way the browser does:
// native-messaging frames on stdin, then reads them back over HTTP. Windows only; needs
// `npm run package` first (CI runs it before the tests).
import { spawn, type ChildProcessWithoutNullStreams } from "node:child_process";
import { existsSync } from "node:fs";
import { request } from "node:http";
import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { encodeFrame } from "../src/core/nativeMessaging";

const EXE = "dist/CustomPresence-Setup.exe";
const PORT = 47900 + Math.floor(Math.random() * 90);
const runnable = process.platform === "win32" && (existsSync(EXE) || !!process.env.CI);

function get(path: string, host = `127.0.0.1:${PORT}`): Promise<{ status: number; body: string }> {
  return new Promise((resolve, reject) => {
    const req = request({ host: "127.0.0.1", port: PORT, path, headers: { Host: host } }, (res) => {
      let body = "";
      res.setEncoding("utf8");
      res.on("data", (c: string) => (body += c));
      res.on("end", () => resolve({ status: res.statusCode ?? 0, body }));
    });
    req.on("error", reject);
    req.end();
  });
}

async function eventually<T>(fn: () => Promise<T>, ok: (v: T) => boolean): Promise<T> {
  for (let i = 0; ; i++) {
    try {
      const v = await fn();
      if (ok(v) || i > 50) return v;
    } catch (e) {
      if (i > 50) throw e;
    }
    await new Promise((r) => setTimeout(r, 100));
  }
}

describe.runIf(runnable)("helper", () => {
  let helper: ChildProcessWithoutNullStreams;

  beforeAll(() => {
    helper = spawn(EXE, ["C:\\fake\\custom_presence_helper.json", "custom-presence@therealestnwah"], {
      env: { ...process.env, CUSTOM_PRESENCE_PORT: String(PORT) },
    });
  });
  afterAll(() => helper.kill());

  it("starts with nothing playing", async () => {
    const res = await eventually(() => get("/playback"), (r) => r.status === 200);
    expect(res.status).toBe(200);
    expect(JSON.parse(res.body)).toMatchObject({ items: [] });
  });

  it("serves the latest playback list from the browser, frames split or not", async () => {
    const items = [{ integration: "youtube", title: "Wörld ✓", url: "https://www.youtube.com/watch?v=x" }];
    const frame = encodeFrame({ type: "playback", items });
    helper.stdin.write(frame.subarray(0, 3));
    helper.stdin.write(frame.subarray(3));
    helper.stdin.write(encodeFrame({ type: "something else", items: [] }));
    const res = await eventually(() => get("/playback"), (r) => JSON.parse(r.body).items.length === 1);
    const snap = JSON.parse(res.body);
    expect(snap.items).toEqual(items);
    expect(typeof snap.updatedAt).toBe("number");
  });

  it("only answers localhost, and only /playback", async () => {
    expect((await get("/playback", "evil.example")).status).toBe(403);
    expect((await get("/playback", "localhost:1234")).status).toBe(200);
    expect((await get("/other")).status).toBe(404);
  });

  it("quits when the browser closes stdin", async () => {
    const exited = new Promise<number | null>((resolve) => helper.on("exit", resolve));
    helper.stdin.end();
    expect(await exited).toBe(0);
  });
});
