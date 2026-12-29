import { ScrimSummary } from "./scrim-summary.model";

/** Lowest first. */
export const TIER_ORDER = [
    "iron",
    "bronze",
    "silver",
    "gold",
    "platinum",
    "emerald",
    "diamond",
    "master",
    "grandmaster",
    "challenger",
];

const DAY = 24 * 60;

export interface ScrimCriteria {
    region: string | null;
    minTier: string | null;
    maxTier: string | null;
    /** "HH:mm", in the visitor's time. */
    from: string | null;
    to: string | null;
}

export function matchesScrim(scrim: ScrimSummary, criteria: ScrimCriteria): boolean {
    return (
        (criteria.region === null || scrim.host.regionCode === criteria.region) &&
        matchesTier(scrim.host.averageTier, criteria) &&
        matchesHours(scrim, criteria)
    );
}

/** A team without any ranked player has no level to compare. */
function matchesTier(tier: string | null, { minTier, maxTier }: ScrimCriteria): boolean {
    if (minTier === null && maxTier === null) {
        return true;
    }
    const level = TIER_ORDER.indexOf(tier ?? "");
    const max = maxTier === null ? TIER_ORDER.length : TIER_ORDER.indexOf(maxTier);
    return level >= 0 && level >= TIER_ORDER.indexOf(minTier ?? "iron") && level <= max;
}

/** The whole match fits between both hours, whatever the day. 22:00 to 02:00 goes past midnight. */
function matchesHours(scrim: ScrimSummary, { from, to }: ScrimCriteria): boolean {
    const begin = scrim.begin.getHours() * 60 + scrim.begin.getMinutes();
    if (to === null) {
        return from === null || begin >= minutesOf(from);
    }
    const start = minutesOf(from ?? "00:00");
    const length = (minutesOf(to) - start + DAY) % DAY || DAY;
    const duration = (scrim.end.getTime() - scrim.begin.getTime()) / 60_000;
    return ((begin - start + DAY) % DAY) + duration <= length;
}

function minutesOf(time: string): number {
    const [hours, minutes] = time.split(":").map(Number);
    return hours! * 60 + minutes!;
}
