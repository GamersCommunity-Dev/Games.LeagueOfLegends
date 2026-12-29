import { ScrimCriteria, matchesScrim } from "./scrim-filter";
import { ScrimSummary } from "./scrim-summary.model";
import { ScrimTeam } from "./scrim-team.model";

const NONE: ScrimCriteria = { region: null, minTier: null, maxTier: null, from: null, to: null };

function scrim(tier: string | null, begin: Date, end: Date): ScrimSummary {
    const host = new ScrimTeam("t", "Team", "0001", null, null, "euw", tier, []);
    return new ScrimSummary("s", begin, end, "bo3", host, null, false, 0, false);
}

const evening = scrim("gold", new Date(2027, 0, 5, 20, 30), new Date(2027, 0, 5, 23, 0));
const night = scrim(null, new Date(2027, 0, 5, 22, 30), new Date(2027, 0, 6, 0, 30));

function matches(item: ScrimSummary, criteria: Partial<ScrimCriteria>): boolean {
    return matchesScrim(item, { ...NONE, ...criteria });
}

describe("matchesScrim", () => {
    it("keeps the teams between both levels", () => {
        expect(matches(evening, { minTier: "silver", maxTier: "gold" })).toBeTrue();
        expect(matches(evening, { minTier: "platinum" })).toBeFalse();
        expect(matches(evening, { maxTier: "silver" })).toBeFalse();
    });

    it("leaves out unranked teams once a level is set", () => {
        expect(matches(night, {})).toBeTrue();
        expect(matches(night, { maxTier: "challenger" })).toBeFalse();
    });

    it("keeps the matches played entirely between both hours", () => {
        expect(matches(evening, { from: "20:30", to: "23:00" })).toBeTrue();
        expect(matches(evening, { from: "20:00", to: "22:00" })).toBeFalse();
        expect(matches(evening, { from: "21:00", to: "23:30" })).toBeFalse();
    });

    it("follows a range past midnight", () => {
        expect(matches(night, { from: "22:00", to: "02:00" })).toBeTrue();
        expect(matches(night, { from: "20:00", to: "23:59" })).toBeFalse();
        expect(matches(evening, { from: "22:00", to: "02:00" })).toBeFalse();
    });

    it("accepts a single hour", () => {
        expect(matches(night, { from: "22:00" })).toBeTrue();
        expect(matches(evening, { to: "23:00" })).toBeTrue();
        expect(matches(night, { to: "23:59" })).toBeFalse();
    });
});
