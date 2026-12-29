export interface RiotIdParts {
    gameName: string | null;
    tagLine: string | null;
}

/**
 * Reads the two Riot ID fields the way players fill them: the tag with its "#", or the whole
 * "Name#TAG" pasted in either field.
 */
export function readRiotId(gameName: string, tagLine: string): RiotIdParts {
    const [name, nameTag] = splitAtHash(gameName);
    const [beforeTag, tag] = splitAtHash(tagLine);

    if (tag === null) {
        return { gameName: name || null, tagLine: nameTag || beforeTag || null };
    }

    return { gameName: beforeTag || name || null, tagLine: tag || nameTag || null };
}

/** Text before and after the first "#"; the second part is null without one. */
function splitAtHash(value: string): [string, string | null] {
    const text = value.replace(/[\p{Cc}\p{Cf}]/gu, "").trim();
    const hash = text.indexOf("#");

    return hash < 0 ? [text, null] : [text.slice(0, hash).trim(), text.slice(hash + 1).trim()];
}
