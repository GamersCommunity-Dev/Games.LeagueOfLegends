import { ScrimRequestDto } from "@features/scrims/dto/scrim-request.dto";
import { ScrimTeam } from "./scrim-team.model";

export class ScrimRequest {
    public constructor(
        public publicId: string,
        public team: ScrimTeam,
    ) {}

    public static fromDto(dto: ScrimRequestDto): ScrimRequest {
        return new ScrimRequest(dto.publicId, ScrimTeam.fromDto(dto.team));
    }
}
