import { TeamCrest } from "@shared/models/team-crest";

export interface TeamCreateRequestDto {
    entitled: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    sentence?: string | null;
}
