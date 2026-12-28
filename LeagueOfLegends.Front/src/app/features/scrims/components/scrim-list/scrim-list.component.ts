import { DatePipe } from "@angular/common";
import { ChangeDetectionStrategy, Component, input } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { ScrimSummary } from "@features/scrims/models/scrim-summary.model";

@Component({
    standalone: true,
    selector: "lol-scrim-list",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe, RouterLink],
    templateUrl: "./scrim-list.component.html",
    styleUrl: "./scrim-list.component.scss",
})
export class ScrimListComponent {
    public readonly scrims = input.required<ScrimSummary[]>();
    public readonly emptyMessage = input.required<string>();

    protected readonly scrimsLink = `${LOL_GAME_URL}/scrims`;
}
