import { ScrimViewerTeamDto } from "@features/scrims/dto/scrim-viewer-team.dto";

/** A team the visitor may sign up as its captain or manager. */
export class ScrimViewerTeam {
    public constructor(
        public publicId: string,
        public entitled: string,
        public busy: boolean,
        public requestPublicId: string | null,
        public refused: boolean,
    ) {}

    public static fromDto(dto: ScrimViewerTeamDto): ScrimViewerTeam {
        return new ScrimViewerTeam(dto.publicId, dto.entitled, dto.busy, dto.requestPublicId ?? null, dto.refused);
    }
}
