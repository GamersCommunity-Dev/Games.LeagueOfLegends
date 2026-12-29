import { TeamCrest } from "@shared/models/team-crest";

export interface TeamUpdateRequestDto {
    entitled?: string;
    tag?: string | null;
    crest?: TeamCrest | null;
    sentence?: string | null;
    layoutJson?: string | null;
}
