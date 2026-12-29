import { ScrimTeamDto } from "@features/scrims/dto/scrim-team.dto";
import { gameTerm } from "@shared/pipes/game-term.pipe";
import { TeamCrest } from "@shared/models/team-crest";
import { ScrimPlayer } from "./scrim-player.model";

export class ScrimTeam {
    public constructor(
        public publicId: string,
        public entitled: string,
        public discriminator: string,
        public tag: string | null,
        public crest: TeamCrest | null,
        public regionCode: string | null,
        public averageTier: string | null,
        public lineUp: ScrimPlayer[],
    ) {}

    public static fromDto(dto: ScrimTeamDto): ScrimTeam {
        return new ScrimTeam(
            dto.publicId,
            dto.entitled,
            dto.discriminator,
            dto.tag ?? null,
            dto.crest ?? null,
            dto.regionCode ?? null,
            dto.averageTier ?? null,
            dto.lineUp.map((player) => ScrimPlayer.fromDto(player)),
        );
    }

    /** Average rank of the line-up. */
    public tierLabel(): string {
        return this.averageTier ? gameTerm(this.averageTier) : $localize`:@@lol.scrim.team.unranked:Unranked`;
    }

    /** Average rank and region, whatever is known of them. */
    public levelLabel(): string {
        const tier = this.tierLabel();
        return this.regionCode ? `${tier} · ${gameTerm(this.regionCode)}` : tier;
    }
}
