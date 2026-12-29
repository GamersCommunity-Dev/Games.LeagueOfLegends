import { Component, model } from "@angular/core";
import { NbButtonModule } from "@nebular/theme";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";
import { CREST_COLORS, CREST_EMBLEMS, TeamCrest } from "@shared/models/team-crest";

/** Picks a logo, then one of its colourings. The crest stays optional. */
@Component({
    standalone: true,
    selector: "lol-team-crest-picker",
    imports: [NbButtonModule, TeamCrestComponent],
    templateUrl: "./team-crest-picker.component.html",
    styleUrl: "./team-crest-picker.component.scss",
})
export class TeamCrestPickerComponent {
    public readonly crest = model<TeamCrest | null>(null);

    protected readonly emblems = CREST_EMBLEMS;
    protected readonly colors = CREST_COLORS;

    protected readonly emblemsLabel = $localize`:@@lol.team.crest.emblems:Logo`;
    protected readonly colorsLabel = $localize`:@@lol.team.crest.colors:Colours`;

    protected emblemLabel(emblem: number): string {
        return $localize`:@@lol.team.crest.emblem:Logo ${emblem}:number:`;
    }

    protected colorLabel(color: number): string {
        return $localize`:@@lol.team.crest.color:Colours ${color}:number:`;
    }

    protected pickEmblem(emblem: number): void {
        this.crest.set({ emblem, color: this.crest()?.emblem === emblem ? this.crest()!.color : 1 });
    }

    protected pickColor(color: number): void {
        const crest = this.crest();
        if (crest) {
            this.crest.set({ ...crest, color });
        }
    }
}
