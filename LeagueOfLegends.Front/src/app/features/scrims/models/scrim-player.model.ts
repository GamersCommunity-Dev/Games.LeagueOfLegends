import { ScrimPlayerDto } from "@features/scrims/dto/scrim-player.dto";
import { gameTerm } from "@shared/pipes/game-term.pipe";

export class ScrimPlayer {
    public constructor(
        public playerPublicId: string,
        public nickname: string,
        public laneCode: string | null,
        public soloTier: string | null,
    ) {}

    public static fromDto(dto: ScrimPlayerDto): ScrimPlayer {
        return new ScrimPlayer(dto.playerPublicId, dto.nickname, dto.laneCode ?? null, dto.soloTier ?? null);
    }

    public laneLabel(): string {
        return gameTerm(this.laneCode);
    }
}
