import { scrimPeriod } from "./scrim-period.util";

describe("scrimPeriod", () => {
    it("ends on the next day when the end time is not after the start time", () => {
        expect(scrimPeriod("2027-01-31", "22:30", "00:30")).toEqual({
            begin: new Date(2027, 0, 31, 22, 30),
            end: new Date(2027, 1, 1, 0, 30),
        });
    });

    it("waits for every field", () => {
        expect(scrimPeriod("", "20:30", "22:30")).toBeNull();
        expect(scrimPeriod("2027-01-31", "20:30", "")).toBeNull();
    });
});
