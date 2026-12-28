import { ScrimTargetDto } from "@features/scrims/dto/scrim-target.dto";

export class ScrimTarget {
    public constructor(public publicId: string) {}

    public static fromDto(dto: ScrimTargetDto): ScrimTarget {
        return new ScrimTarget(dto.publicId);
    }
}
