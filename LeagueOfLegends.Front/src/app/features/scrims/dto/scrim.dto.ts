import { ScrimRequestDto } from "./scrim-request.dto";
import { ScrimSummaryDto } from "./scrim-summary.dto";
import { ScrimViewerTeamDto } from "./scrim-viewer-team.dto";

export interface ScrimDto {
    summary: ScrimSummaryDto;
    requests: ScrimRequestDto[];
    viewerTeams: ScrimViewerTeamDto[];
    canWithdraw: boolean;
}
