import { TeamCrest } from "@shared/models/team-crest";
import { ScrimPlayerDto } from "./scrim-player.dto";

export interface ScrimTeamDto {
    publicId: string;
    entitled: string;
    discriminator: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    regionCode?: string | null;
    averageTier?: string | null;
    lineUp: ScrimPlayerDto[];
}
