import { TeamCrest } from "@shared/models/team-crest";

export interface TeamSummaryDto {
    publicId: string;
    entitled: string;
    discriminator: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    sentence?: string | null;
    regionCode?: string | null;
    creationDate: string;
    memberCount: number;
    playerSlotCount: number;
}
