import { ChangeDetectionStrategy, Component, computed, input, linkedSignal, output, signal } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { PostableTeam } from "@features/lfg/models/postable-team.model";
import { ScrimCreateRequestDto } from "@features/scrims/dto/scrim-create-request.dto";
import { scrimErrorMessage } from "@features/scrims/models/scrim-error";
import { SCRIM_FORMATS } from "@features/scrims/models/scrim-format";
import { NbButtonModule, NbInputModule, NbSelectModule } from "@nebular/theme";
import { scrimPeriod } from "./scrim-period.util";

@Component({
    standalone: true,
    selector: "lol-scrim-form",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [FormsModule, NbButtonModule, NbInputModule, NbSelectModule],
    templateUrl: "./scrim-form.component.html",
    styleUrl: "./scrim-form.component.scss",
})
export class ScrimFormComponent {
    /** Teams the visitor leads. */
    public readonly teams = input.required<PostableTeam[]>();
    public readonly saving = input(false);
    public readonly errorCode = input<string | null>(null);

    public readonly propose = output<ScrimCreateRequestDto>();

    protected readonly formats = SCRIM_FORMATS;
    protected readonly errorMessage = scrimErrorMessage;

    protected readonly team = linkedSignal(() => this.teams()[0]?.publicId ?? "");
    protected readonly date = signal("");
    protected readonly beginTime = signal("20:30");
    protected readonly endTime = signal("23:00");
    protected readonly format = signal("bo3");

    protected readonly period = computed(() => scrimPeriod(this.date(), this.beginTime(), this.endTime()));
    protected readonly inPast = computed(() => (this.period()?.begin.getTime() ?? Infinity) <= Date.now());
    protected readonly canSave = computed(
        () => !this.saving() && this.team() !== "" && this.period() !== null && !this.inPast(),
    );

    protected submit(): void {
        const period = this.period();
        if (this.canSave() && period) {
            this.propose.emit({
                teamPublicId: this.team(),
                begin: period.begin.toISOString(),
                end: period.end.toISOString(),
                format: this.format(),
            });
        }
    }
}
