import type { Playback } from "./types";

/** Message the extension sends the helper: the full list of tabs currently showing media. */
export interface PlaybackMessage {
  type: "playback";
  items: Playback[];
}

/** What the helper serves to the plugin at GET /playback. */
export interface HelperSnapshot {
  items: Playback[];
  updatedAt: number;
}

/** Native messaging frames are a 4-byte little-endian length followed by UTF-8 JSON. */
export function encodeFrame(message: unknown): Uint8Array {
  const body = new TextEncoder().encode(JSON.stringify(message));
  const out = new Uint8Array(4 + body.length);
  new DataView(out.buffer).setUint32(0, body.length, true);
  out.set(body, 4);
  return out;
}

export function isPlaybackMessage(m: unknown): m is PlaybackMessage {
  return !!m && typeof m === "object" && (m as PlaybackMessage).type === "playback" && Array.isArray((m as PlaybackMessage).items);
}
