import { Component, computed, effect, input, output, signal, untracked } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { isRichHtmlBlank, RichEditorComponent } from "@gamerscommunity-dev/gc-ui";
import { TeamCrestPickerComponent } from "@features/teams/components/team-crest-picker/team-crest-picker.component";
import { TeamUpdateRequestDto } from "@features/teams/dto/team-update-request.dto";
import { TeamSheet } from "@features/teams/models/team-sheet.model";
import { NbButtonModule, NbCardModule, NbInputModule } from "@nebular/theme";
import { sameCrest, TeamCrest } from "@shared/models/team-crest";

@Component({
    standalone: true,
    selector: "lol-team-admin",
    imports: [FormsModule, RichEditorComponent, NbButtonModule, NbCardModule, NbInputModule, TeamCrestPickerComponent],
    templateUrl: "./team-admin.component.html",
    styleUrl: "./team-admin.component.scss",
})
export class TeamAdminComponent {
    public readonly sheet = input.required<TeamSheet>();
    public readonly saving = input(false);
    public readonly errorCode = input<string | null>(null);

    public readonly save = output<TeamUpdateRequestDto>();
    public readonly cancel = output<void>();
    public readonly disband = output<string>();

    protected readonly entitled = signal("");
    protected readonly tag = signal("");
    protected readonly crest = signal<TeamCrest | null>(null);
    protected readonly sentence = signal("");
    protected readonly sentencePlaceholder = $localize`:@@lol.team.form.sentencePlaceholder:Team catchphrase…`;

    protected readonly disbandOpen = signal(false);
    protected readonly confirmation = signal("");

    protected readonly disbandPlaceholder = computed(() => this.sheet().handleLabel());

    /** Typing the full handle is the only way to arm the button, as the microservice requires it. */
    protected readonly canDisband = computed(
        () => !this.saving() && this.confirmation().trim() === this.sheet().handleLabel(),
    );

    /** Only the touched fields are sent: an absent field keeps its value. Null when nothing was touched. */
    protected readonly changes = computed<TeamUpdateRequestDto | null>(() => {
        const sheet = this.sheet();
        const request: TeamUpdateRequestDto = {};

        const entitled = this.entitled().trim();
        if (entitled !== sheet.entitled) {
            request.entitled = entitled;
        }

        const tag = this.tag().trim();
        const nextTag = tag.length > 0 ? tag : null;
        if (nextTag !== sheet.tag) {
            request.tag = nextTag;
        }

        if (!sameCrest(this.crest(), sheet.crest)) {
            request.crest = this.crest();
        }

        const sentence = isRichHtmlBlank(this.sentence()) ? null : this.sentence();
        if (sentence !== sheet.sentence) {
            request.sentence = sentence;
        }

        return Object.keys(request).length > 0 ? request : null;
    });

    public constructor() {
        effect(() => {
            const sheet = this.sheet();
            untracked(() => {
                this.entitled.set(sheet.entitled);
                this.tag.set(sheet.tag ?? "");
                this.crest.set(sheet.crest);
                this.sentence.set(sheet.sentence ?? "");
            });
        });
    }

    protected submit(): void {
        const request = this.changes();
        if (request) {
            this.save.emit(request);
        }
    }
}
