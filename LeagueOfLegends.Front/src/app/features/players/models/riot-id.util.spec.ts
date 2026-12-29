import { readRiotId } from "./riot-id.util";

describe("readRiotId", () => {
    const expected = { gameName: "Hide on bush", tagLine: "0999" };

    it("keeps separate fields as typed", () => {
        expect(readRiotId(" Hide on bush ", " 0999 ")).toEqual(expected);
    });

    it("drops the # typed before the tag", () => {
        expect(readRiotId("Hide on bush", "#0999")).toEqual(expected);
    });

    it("splits a whole Riot ID pasted in either field", () => {
        expect(readRiotId("Hide on bush#0999", "")).toEqual(expected);
        expect(readRiotId("Hide on bush #0999", "EUW")).toEqual(expected);
        expect(readRiotId("", "Hide on bush#0999")).toEqual(expected);
    });

    it("ignores the direction marks copied with a Riot ID", () => {
        expect(readRiotId("\u2066Hide on bush\u2069", "\u2066#0999\u2069")).toEqual(expected);
    });

    it("returns null for empty fields", () => {
        expect(readRiotId(" ", "#")).toEqual({ gameName: null, tagLine: null });
    });
});
