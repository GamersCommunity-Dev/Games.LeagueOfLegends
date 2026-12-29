import { TeamCrest } from "@shared/models/team-crest";
import { TeamMemberDto } from "./team-member.dto";

export interface TeamSheetDto {
    publicId: string;
    entitled: string;
    discriminator: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    sentence?: string | null;
    layoutJson?: string | null;
    regionCode?: string | null;
    creationDate: string;
    memberCount: number;
    playerSlotCount: number;
    members?: TeamMemberDto[];
    viewerRank?: string | null;
    viewerApplicationStatus?: string | null;
    viewerApplicationPublicId?: string | null;
    pendingApplicationCount?: number;
}
