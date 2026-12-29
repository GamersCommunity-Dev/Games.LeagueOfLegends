// Downloads the Clash team logos into public/lol-crests, shrunk to the size the pages show.
// The artwork belongs to Riot Games, so it stays out of git: run `npm run crests` after cloning.
// Logos and colourings on offer: src/app/shared/models/team-crest.ts.

import { mkdir, writeFile } from "node:fs/promises";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import sharp from "sharp";

const CDN =
    "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/assets/clash/roster-logos";
const OUTPUT = join(dirname(fileURLToPath(import.meta.url)), "..", "public", "lol-crests");

const LAST_EMBLEM = 90;
const LAST_COLOR = 5;
/** Riot brands (MSI, Worlds), left out of the picker too. */
const BRAND_EMBLEMS = [49, 52, 75, 76, 80];

/** The largest crest is shown at 112 px: enough for a dense screen without the 1000 px originals. */
const SIZE = 224;
const PARALLEL = 8;
const ATTEMPTS = 3;

const crests = Array.from({ length: LAST_EMBLEM }, (_, index) => index + 1)
    .filter((emblem) => !BRAND_EMBLEMS.includes(emblem))
    .flatMap((emblem) => Array.from({ length: LAST_COLOR }, (_, index) => [emblem, index + 1]));

async function download(url, attempt = 1) {
    try {
        const response = await fetch(url);
        if (!response.ok) {
            throw new Error(`${response.status} ${url}`);
        }
        return Buffer.from(await response.arrayBuffer());
    } catch (error) {
        if (attempt === ATTEMPTS) {
            throw error;
        }
        await new Promise((resolve) => setTimeout(resolve, attempt * 1000));
        return download(url, attempt + 1);
    }
}

const failures = [];
const waiting = [...crests];

async function work() {
    for (let next = waiting.shift(); next; next = waiting.shift()) {
        const [emblem, color] = next;
        try {
            const original = await download(`${CDN}/${emblem}/${color}.png`);
            const crest = await sharp(original).resize(SIZE, SIZE).webp({ quality: 85 }).toBuffer();
            await writeFile(join(OUTPUT, `${emblem}-${color}.webp`), crest);
        } catch (error) {
            failures.push(`${emblem}-${color}: ${error.message}`);
        }
    }
}

await mkdir(OUTPUT, { recursive: true });
await Promise.all(Array.from({ length: PARALLEL }, work));

console.log(`Downloaded ${crests.length - failures.length} crests into public/lol-crests`);
if (failures.length > 0) {
    console.error(`Failed:\n  ${failures.join("\n  ")}`);
    process.exit(1);
}
