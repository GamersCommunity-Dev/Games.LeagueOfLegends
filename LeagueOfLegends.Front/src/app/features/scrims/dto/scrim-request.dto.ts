import { ScrimTeamDto } from "./scrim-team.dto";

export interface ScrimRequestDto {
    publicId: string;
    team: ScrimTeamDto;
}
