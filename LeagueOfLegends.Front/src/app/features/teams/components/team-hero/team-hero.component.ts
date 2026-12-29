import { DatePipe } from "@angular/common";
import { Component, computed, inject, input, model, resource } from "@angular/core";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { PlatformGamesService } from "@core/services/platform-games.service";
import { TeamSheet } from "@features/teams/models/team-sheet.model";
import { ShareButtonComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbIconModule } from "@nebular/theme";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";
import { firstValueFrom } from "rxjs";

@Component({
    standalone: true,
    selector: "lol-team-hero",
    imports: [DatePipe, GameTermPipe, NbButtonModule, NbIconModule, ShareButtonComponent, TeamCrestComponent],
    templateUrl: "./team-hero.component.html",
    styleUrl: "./team-hero.component.scss",
})
export class TeamHeroComponent {
    public readonly team = input.required<TeamSheet>();
    public readonly canEdit = input(false);
    public readonly settingsOpen = model(false);

    protected readonly games = resource({
        loader: () => firstValueFrom(this.platformGames.list()).catch(() => []),
        defaultValue: [],
    });

    protected readonly currentGame = computed(() => this.games.value().find((game) => game.url === LOL_GAME_URL));

    protected readonly sharePath = computed(() => `${LOL_GAME_URL}/teams/${this.team().publicId}`);

    protected readonly gameNameFallback = $localize`:@@lol.game.name:League of Legends`;

    private readonly platformGames = inject(PlatformGamesService);
}
