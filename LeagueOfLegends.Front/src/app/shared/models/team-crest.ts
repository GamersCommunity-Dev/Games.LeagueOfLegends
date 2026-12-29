/** Clash logo worn by a team, in one of the five colourings the game ships for it. */
export interface TeamCrest {
    emblem: number;
    color: number;
}

export const CREST_COLORS: readonly number[] = [1, 2, 3, 4, 5];

/** Logos of the MSI and Worlds events: they are Riot brands, which fan projects may not use. */
const BRAND_EMBLEMS: readonly number[] = [49, 52, 75, 76, 80];

const LAST_EMBLEM = 90;

export const CREST_EMBLEMS: readonly number[] = Array.from({ length: LAST_EMBLEM }, (_, index) => index + 1).filter(
    (emblem) => !BRAND_EMBLEMS.includes(emblem),
);

export function sameCrest(left: TeamCrest | null, right: TeamCrest | null): boolean {
    return left?.emblem === right?.emblem && left?.color === right?.color;
}
