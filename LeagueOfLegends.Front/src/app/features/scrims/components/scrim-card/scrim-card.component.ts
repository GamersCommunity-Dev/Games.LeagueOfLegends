import { DatePipe } from "@angular/common";
import { ChangeDetectionStrategy, Component, computed, input } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { ScrimSummary } from "@features/scrims/models/scrim-summary.model";
import { NbIconModule } from "@nebular/theme";
import { RankEmblemComponent } from "@shared/components/rank-emblem/rank-emblem.component";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";

/** A scrim among search results: who plays, at what level and when. */
@Component({
    standalone: true,
    selector: "lol-scrim-card",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe, RouterLink, NbIconModule, GameTermPipe, RankEmblemComponent, TeamCrestComponent],
    templateUrl: "./scrim-card.component.html",
    styleUrl: "./scrim-card.component.scss",
})
export class ScrimCardComponent {
    public readonly scrim = input.required<ScrimSummary>();

    protected readonly link = computed(() => [`${LOL_GAME_URL}/scrims`, this.scrim().publicId]);
    protected readonly name = computed(() =>
        this.scrim().opponent ? this.scrim().title() : this.scrim().host.entitled,
    );
}
