import { DatePipe } from "@angular/common";
import { Component, computed, inject, input, resource, signal } from "@angular/core";
import { Router, RouterLink } from "@angular/router";
import { DecisionPromptComponent, ShareButtonComponent, SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { ScrimAskComponent } from "@features/scrims/components/scrim-ask/scrim-ask.component";
import { ScrimTeamComponent } from "@features/scrims/components/scrim-team/scrim-team.component";
import { scrimErrorCode, scrimErrorMessage } from "@features/scrims/models/scrim-error";
import { ScrimRequest } from "@features/scrims/models/scrim-request.model";
import { Scrim } from "@features/scrims/models/scrim.model";
import { ScrimRequestsService } from "@features/scrims/services/scrim-requests.service";
import { ScrimsService } from "@features/scrims/services/scrims.service";
import { NbButtonModule, NbCardModule, NbIconModule, NbToastrService } from "@nebular/theme";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom, Observable } from "rxjs";

@Component({
    standalone: true,
    selector: "lol-scrim-sheet",
    imports: [
        DatePipe,
        RouterLink,
        NbButtonModule,
        NbCardModule,
        NbIconModule,
        DecisionPromptComponent,
        ShareButtonComponent,
        SkeletonTextComponent,
        ScrimAskComponent,
        ScrimTeamComponent,
    ],
    templateUrl: "./scrim-sheet.component.html",
    styleUrl: "./scrim-sheet.component.scss",
})
export class ScrimSheetComponent {
    /** Of the route. */
    public readonly publicId = input.required<string>();

    protected readonly membership = inject(GameMembershipStore);

    protected readonly scrimsLink = `${LOL_GAME_URL}/scrims`;
    protected readonly sharePath = computed(() => `${LOL_GAME_URL}/scrims/${this.publicId()}`);
    protected readonly errorMessage = scrimErrorMessage;

    protected readonly prompts = {
        cancel: {
            heading: $localize`:@@lol.scrim.cancel.heading:Cancel this scrim?`,
            message: $localize`:@@lol.scrim.cancel.message:The other teams are told. This cannot be undone.`,
            confirm: $localize`:@@lol.scrim.cancel.confirm:Cancel the scrim`,
        },
        withdraw: {
            heading: $localize`:@@lol.scrim.withdraw.heading:Withdraw from the match?`,
            message: $localize`:@@lol.scrim.withdraw.message:Both teams are told, and the host looks for another opponent.`,
            confirm: $localize`:@@lol.scrim.withdraw.confirm:Withdraw my team`,
        },
    };
    protected readonly keepLabel = $localize`:@@lol.scrim.cancel.keep:Keep the match`;

    protected readonly saving = signal(false);
    protected readonly errorCode = signal<string | null>(null);

    /** Decision that waits for a confirmation. */
    protected readonly asking = signal<"cancel" | "withdraw" | null>(null);
    protected readonly prompt = computed(() => this.prompts[this.asking() ?? "cancel"]);

    /** Waits for the session: it decides what the visitor may see and do. */
    protected readonly scrim = resource({
        params: () => (this.membership.loading() ? undefined : { publicId: this.publicId() }),
        loader: ({ params }) => firstValueFrom(this.scrims.getByPublicId(params.publicId)),
    });

    protected readonly loading = computed(() => this.membership.loading() || ResourceUtils.isPending(this.scrim));
    protected readonly failure = computed(() =>
        this.scrim.status() === "error" ? scrimErrorMessage(scrimErrorCode(this.scrim.error())) : null,
    );

    private readonly requests = inject(ScrimRequestsService);
    private readonly router = inject(Router);
    private readonly scrims = inject(ScrimsService);
    private readonly toastr = inject(NbToastrService);

    protected async onAsk(teamPublicId: string): Promise<void> {
        if (await this.apply(this.requests.create({ scrimPublicId: this.publicId(), teamPublicId }))) {
            this.toastr.success("", $localize`:@@lol.scrim.toast.sent:Request sent`);
        }
    }

    protected async onTakeBack(publicId: string): Promise<void> {
        if (await this.apply(this.requests.remove({ publicId }))) {
            this.toastr.success("", $localize`:@@lol.scrim.toast.takenBack:Request taken back`);
        }
    }

    protected async onReview(request: ScrimRequest, accept: boolean): Promise<void> {
        const name = request.team.entitled;
        if (!(await this.apply(this.requests.review({ publicId: request.publicId, accept })))) {
            return;
        }
        this.toastr.success(
            "",
            accept
                ? $localize`:@@lol.scrim.toast.accepted:Match confirmed against ${name}:team:`
                : $localize`:@@lol.scrim.toast.declined:Request of ${name}:team: declined`,
        );
    }

    protected async onConfirm(): Promise<void> {
        const publicId = this.publicId();
        if (this.asking() === "withdraw") {
            await this.apply(this.scrims.withdraw({ publicId }));
        } else if (await this.run(this.scrims.cancel({ publicId }))) {
            await this.router.navigate([this.scrimsLink], { replaceUrl: true });
        }
        this.asking.set(null);
    }

    /** Shows the scrim the server answers with. After a refusal, reads it again: it changed in the meantime. */
    private async apply(request: Observable<Scrim>): Promise<boolean> {
        const scrim = await this.run(request);
        if (scrim) {
            this.scrim.set(scrim);
        } else {
            this.scrim.reload();
        }
        return scrim !== null;
    }

    private async run<T>(request: Observable<T>): Promise<T | null> {
        this.saving.set(true);
        this.errorCode.set(null);
        try {
            return await firstValueFrom(request);
        } catch (error: unknown) {
            this.errorCode.set(scrimErrorCode(error));
            return null;
        } finally {
            this.saving.set(false);
        }
    }
}
