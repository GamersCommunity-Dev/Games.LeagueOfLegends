import { Component, computed, inject, input, resource } from "@angular/core";
import { RouterLink } from "@angular/router";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { PlayerTeam } from "@features/teams/models/player-team.model";
import { TeamsService } from "@features/teams/services/teams.service";
import { NbIconModule } from "@nebular/theme";
import { LaneIconComponent } from "@shared/components/lane-icon/lane-icon.component";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";
import { firstValueFrom } from "rxjs";

@Component({
    standalone: true,
    selector: "lol-player-teams",
    imports: [RouterLink, GameTermPipe, LaneIconComponent, NbIconModule, SkeletonComponent, TeamCrestComponent],
    templateUrl: "./player-teams.component.html",
    styleUrl: "./player-teams.component.scss",
})
export class PlayerTeamsComponent {
    public readonly playerPublicId = input.required<string>();
    public readonly previewTeams = input<PlayerTeam[] | null>(null);

    protected readonly placeholders = [0, 1];
    protected readonly foundTeamLink = `${LOL_GAME_URL}/teams/new`;

    protected readonly own = computed(() => this.membership.playerPublicId() === this.playerPublicId());

    protected readonly teams = resource({
        params: () => {
            if (this.previewTeams()) {
                return undefined;
            }
            return { playerPublicId: this.playerPublicId() };
        },
        loader: ({ params }) => firstValueFrom(this.teamsService.listByPlayer(params.playerPublicId)),
        defaultValue: [] as PlayerTeam[],
    });

    private readonly membership = inject(GameMembershipStore);
    private readonly teamsService = inject(TeamsService);

    protected items(): PlayerTeam[] {
        return this.previewTeams() ?? this.teams.value();
    }

    protected loading(): boolean {
        return !this.previewTeams() && this.teams.isLoading();
    }

    protected teamLink(publicId: string): string[] {
        return [`${LOL_GAME_URL}/teams`, publicId];
    }
}
