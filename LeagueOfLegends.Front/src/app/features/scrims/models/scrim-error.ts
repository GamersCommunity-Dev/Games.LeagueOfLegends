import { HttpErrorResponse } from "@angular/common/http";

/** Refusal code of the microservice, read from the body. */
export function scrimErrorCode(error: unknown): string {
    return ((error as HttpErrorResponse)?.error as { Code?: string } | null)?.Code ?? "UNKNOWN";
}

export function scrimErrorMessage(code: string): string {
    switch (code) {
        case "SCRIM_NOT_FOUND":
            return $localize`:@@lol.scrim.error.notFound:This scrim no longer exists.`;
        case "SCRIM_STARTED":
            return $localize`:@@lol.scrim.error.started:This scrim has already started.`;
        case "SCRIM_TAKEN":
            return $localize`:@@lol.scrim.error.taken:This scrim already has an opponent.`;
        case "SCRIM_TEAM_BUSY":
            return $localize`:@@lol.scrim.error.busy:The team already plays a confirmed match at that time.`;
        case "SCRIM_REFUSED":
            return $localize`:@@lol.scrim.error.refused:The host already declined your team.`;
        case "SCRIM_REQUEST_NOT_FOUND":
            return $localize`:@@lol.scrim.error.requestGone:This team is no longer asking for the match.`;
        case "SCRIM_DATES":
            return $localize`:@@lol.scrim.error.dates:A scrim starts within three months and lasts 12 hours at most.`;
        case "SCRIM_LIMIT":
            return $localize`:@@lol.scrim.error.limit:Your team already proposes 10 scrims.`;
        case "TEAM_RANK_REQUIRED":
        case "TEAM_MEMBER_REQUIRED":
            return $localize`:@@lol.scrim.error.forbidden:Only the captain and the manager act for their team.`;
        case "MUTED":
            return $localize`:@@lol.scrim.error.muted:You are muted and cannot publish.`;
        default:
            return $localize`:@@lol.scrim.error.unknown:This did not work. Try again in a moment.`;
    }
}
