import { TeamCrest } from "@shared/models/team-crest";

export interface PlayerTeamDto {
    publicId: string;
    entitled: string;
    discriminator: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    regionCode?: string | null;
    rank: string;
    laneCode?: string | null;
    rosterKind?: string | null;
    memberCount: number;
    playerSlotCount: number;
}
