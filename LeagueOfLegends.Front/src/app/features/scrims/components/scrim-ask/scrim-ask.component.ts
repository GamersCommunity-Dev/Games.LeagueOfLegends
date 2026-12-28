import { ChangeDetectionStrategy, Component, input, output } from "@angular/core";
import { ScrimViewerTeam } from "@features/scrims/models/scrim-viewer-team.model";
import { NbButtonModule } from "@nebular/theme";

/** Asks for the match with each team the visitor leads. */
@Component({
    standalone: true,
    selector: "lol-scrim-ask",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [NbButtonModule],
    templateUrl: "./scrim-ask.component.html",
    styleUrl: "./scrim-ask.component.scss",
})
export class ScrimAskComponent {
    public readonly host = input.required<string>();
    public readonly teams = input.required<ScrimViewerTeam[]>();
    public readonly saving = input(false);

    /** Public id of the team that asks. */
    public readonly ask = output<string>();

    /** Public id of the request taken back. */
    public readonly takeBack = output<string>();
}
