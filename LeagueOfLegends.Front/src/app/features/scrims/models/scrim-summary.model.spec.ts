import { ScrimSummaryDto } from "@features/scrims/dto/scrim-summary.dto";
import { ScrimTeamDto } from "@features/scrims/dto/scrim-team.dto";
import { ScrimSummary } from "./scrim-summary.model";

const team = (entitled: string): ScrimTeamDto => ({
    publicId: entitled,
    entitled,
    discriminator: "0001",
    averageTier: "gold",
    regionCode: "euw",
    lineUp: [],
});

function summary(dto: Partial<ScrimSummaryDto> = {}): ScrimSummary {
    return ScrimSummary.fromDto({
        publicId: "scrim",
        begin: "2027-01-07T20:00:00Z",
        end: "2027-01-07T22:00:00Z",
        format: "bo3",
        host: team("Nightfall"),
        canManage: false,
        pendingRequestCount: 0,
        viewerRequested: false,
        ...dto,
    });
}

describe("ScrimSummary", () => {
    it("tells who looks for an opponent, then who plays whom", () => {
        expect(summary().title()).toBe("Nightfall is looking for an opponent");
        expect(summary({ opponent: team("Redwood") }).title()).toBe("Nightfall vs Redwood");
    });

    it("puts forward what concerns the teams of the visitor", () => {
        expect(summary().isActive()).toBeFalse();
        expect(summary({ canManage: true, pendingRequestCount: 2 }).statusLabel()).toContain("2");
        expect(summary({ viewerRequested: true }).statusLabel()).toBe("Request sent");
        expect(summary({ opponent: team("Redwood"), viewerRequested: true }).statusLabel()).toBe("Match confirmed");
    });

    it("sums up the level of the host", () => {
        expect(summary().host.levelLabel()).toBe("Gold · EU West");
    });
});
