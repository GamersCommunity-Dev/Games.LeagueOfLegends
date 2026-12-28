import { ScrimTeamDto } from "./scrim-team.dto";

export interface ScrimSummaryDto {
    publicId: string;
    begin: string;
    end: string;
    format: string;
    host: ScrimTeamDto;
    opponent?: ScrimTeamDto | null;
    canManage: boolean;
    pendingRequestCount: number;
    viewerRequested: boolean;
}
