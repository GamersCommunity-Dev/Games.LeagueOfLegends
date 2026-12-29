import { Component, computed, input } from "@angular/core";
import { TeamCrest } from "@shared/models/team-crest";
import { teamCrestUrl } from "./team-crest-url";

/** Logo of a team. Decorative: the team name always stands next to it. */
@Component({
    standalone: true,
    selector: "lol-team-crest",
    templateUrl: "./team-crest.component.html",
    styleUrl: "./team-crest.component.scss",
})
export class TeamCrestComponent {
    public readonly crest = input.required<TeamCrest>();
    public readonly size = input(48);

    protected readonly url = computed(() => teamCrestUrl(this.crest()));
}
