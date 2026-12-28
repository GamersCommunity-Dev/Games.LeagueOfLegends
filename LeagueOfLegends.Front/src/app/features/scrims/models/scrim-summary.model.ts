import { ScrimSummaryDto } from "@features/scrims/dto/scrim-summary.dto";
import { scrimFormatLabel } from "./scrim-format";
import { ScrimTeam } from "./scrim-team.model";

export class ScrimSummary {
    public constructor(
        public publicId: string,
        public begin: Date,
        public end: Date,
        public format: string,
        public host: ScrimTeam,
        public opponent: ScrimTeam | null,
        public canManage: boolean,
        public pendingRequestCount: number,
        public viewerRequested: boolean,
    ) {}

    public static fromDto(dto: ScrimSummaryDto): ScrimSummary {
        return new ScrimSummary(
            dto.publicId,
            new Date(dto.begin),
            new Date(dto.end),
            dto.format,
            ScrimTeam.fromDto(dto.host),
            dto.opponent ? ScrimTeam.fromDto(dto.opponent) : null,
            dto.canManage,
            dto.pendingRequestCount,
            dto.viewerRequested,
        );
    }

    public title(): string {
        return this.opponent
            ? $localize`:@@lol.scrim.title.match:${this.host.entitled}:host: vs ${this.opponent.entitled}:opponent:`
            : $localize`:@@lol.scrim.title.open:${this.host.entitled}:host: is looking for an opponent`;
    }

    public formatLabel(): string {
        return scrimFormatLabel(this.format);
    }

    /** Where the scrim stands, for whoever looks at it. */
    public statusLabel(): string {
        if (this.opponent) {
            return $localize`:@@lol.scrim.status.confirmed:Match confirmed`;
        }
        if (this.pendingRequestCount > 0) {
            return $localize`:@@lol.scrim.status.received:Requests received: ${this.pendingRequestCount}:count:`;
        }
        return this.viewerRequested
            ? $localize`:@@lol.scrim.status.sent:Request sent`
            : $localize`:@@lol.scrim.status.open:Opponent wanted`;
    }

    /** Something concerns the visitor's teams. */
    public isActive(): boolean {
        return this.opponent !== null || this.pendingRequestCount > 0 || this.viewerRequested;
    }

    public hasStarted(): boolean {
        return this.begin.getTime() <= Date.now();
    }
}
