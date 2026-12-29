import { Component, computed, input } from "@angular/core";
import { TeamCrest } from "@shared/models/team-crest";
import { environment } from "environments/environment";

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

    protected readonly url = computed(
        () => `${environment.assetsUrl}/lol-crests/${this.crest().emblem}-${this.crest().color}.webp`,
    );
}
