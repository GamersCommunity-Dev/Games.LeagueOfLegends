import { ChangeDetectionStrategy, Component, computed, input } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { ScrimTeam } from "@features/scrims/models/scrim-team.model";
import { NbButtonModule } from "@nebular/theme";
import { LaneIconComponent } from "@shared/components/lane-icon/lane-icon.component";
import { RankEmblemComponent } from "@shared/components/rank-emblem/rank-emblem.component";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";

/** A team as its opponents size it up. Buttons put inside sit next to the link to its sheet. */
@Component({
    standalone: true,
    selector: "lol-scrim-team",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, NbButtonModule, LaneIconComponent, RankEmblemComponent, TeamCrestComponent],
    templateUrl: "./scrim-team.component.html",
    styleUrl: "./scrim-team.component.scss",
})
export class ScrimTeamComponent {
    public readonly team = input.required<ScrimTeam>();

    /** Names the players on one line. */
    public readonly compact = input(false);

    protected readonly teamsLink = `${LOL_GAME_URL}/teams`;
    protected readonly playersLink = `${LOL_GAME_URL}/players`;
    protected readonly names = computed(() =>
        this.team()
            .lineUp.map((player) => player.nickname)
            .join(", "),
    );
}
