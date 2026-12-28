import { ScrimDto } from "@features/scrims/dto/scrim.dto";
import { ScrimRequest } from "./scrim-request.model";
import { ScrimSummary } from "./scrim-summary.model";
import { ScrimViewerTeam } from "./scrim-viewer-team.model";

export class Scrim {
    public constructor(
        public summary: ScrimSummary,
        public requests: ScrimRequest[],
        public viewerTeams: ScrimViewerTeam[],
        public canWithdraw: boolean,
    ) {}

    public static fromDto(dto: ScrimDto): Scrim {
        return new Scrim(
            ScrimSummary.fromDto(dto.summary),
            dto.requests.map((request) => ScrimRequest.fromDto(request)),
            dto.viewerTeams.map((team) => ScrimViewerTeam.fromDto(team)),
            dto.canWithdraw,
        );
    }
}
