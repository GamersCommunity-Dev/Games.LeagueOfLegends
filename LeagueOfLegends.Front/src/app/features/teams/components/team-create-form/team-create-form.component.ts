import { Component, computed, input, output, signal } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { isRichHtmlBlank, RichEditorComponent } from "@gamerscommunity-dev/gc-ui";
import { TeamCrestPickerComponent } from "@features/teams/components/team-crest-picker/team-crest-picker.component";
import { TeamCreateRequestDto } from "@features/teams/dto/team-create-request.dto";
import { NbButtonModule, NbInputModule } from "@nebular/theme";
import { TeamCrestComponent } from "@shared/components/team-crest/team-crest.component";
import { TeamCrest } from "@shared/models/team-crest";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";

@Component({
    standalone: true,
    selector: "lol-team-create-form",
    imports: [
        FormsModule,
        GameTermPipe,
        RichEditorComponent,
        NbButtonModule,
        NbInputModule,
        TeamCrestComponent,
        TeamCrestPickerComponent,
    ],
    templateUrl: "./team-create-form.component.html",
    styleUrl: "./team-create-form.component.scss",
})
export class TeamCreateFormComponent {
    /** Region the team takes from its founder. */
    public readonly regionCode = input<string | null>(null);

    public readonly saving = input(false);
    public readonly errorCode = input<string | null>(null);

    public readonly create = output<TeamCreateRequestDto>();

    protected readonly namePlaceholder = $localize`:@@lol.team.form.name:Team name`;
    protected readonly sentencePlaceholder = $localize`:@@lol.team.form.sentencePlaceholder:Team catchphrase…`;

    protected readonly entitled = signal("");
    protected readonly tag = signal("");
    protected readonly crest = signal<TeamCrest | null>(null);
    protected readonly sentence = signal("");

    protected readonly tagValid = computed(() => /^([A-Za-z0-9]{2,5})?$/.test(this.tag().trim()));

    protected readonly canSave = computed(() => {
        const name = this.entitled().trim();
        return !this.saving() && name.length >= 3 && name.length <= 50 && this.tagValid();
    });

    protected submit(): void {
        if (!this.canSave()) {
            return;
        }

        const tag = this.tag().trim();
        this.create.emit({
            entitled: this.entitled().trim(),
            tag: tag.length > 0 ? tag : null,
            crest: this.crest(),
            sentence: isRichHtmlBlank(this.sentence()) ? null : this.sentence(),
        });
    }
}
