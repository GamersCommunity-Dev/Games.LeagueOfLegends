import { TeamCrest } from "@shared/models/team-crest";
import { environment } from "environments/environment";

export function teamCrestUrl(crest: TeamCrest): string {
    return `${environment.assetsUrl}/lol-crests/${crest.emblem}-${crest.color}.webp`;
}
