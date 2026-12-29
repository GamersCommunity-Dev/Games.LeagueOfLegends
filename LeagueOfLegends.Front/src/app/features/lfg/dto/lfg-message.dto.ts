import { LfgAdDto } from "@gamerscommunity-dev/gc-widgets";
import { TeamCrest } from "@shared/models/team-crest";

export interface LfgMessageDto extends LfgAdDto {
    regionCode?: string | null;
    laneCode?: string | null;
    teamPublicId?: string | null;
    teamName?: string | null;
    teamDiscriminator?: string | null;
    teamTag?: string | null;
    teamCrest?: TeamCrest | null;
}
