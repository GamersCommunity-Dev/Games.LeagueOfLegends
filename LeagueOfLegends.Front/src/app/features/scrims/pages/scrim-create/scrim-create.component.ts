import { Component, computed, inject, resource, signal } from "@angular/core";
import { Router } from "@angular/router";
import { SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { PostableTeamsService } from "@features/lfg/services/postable-teams.service";
import { ScrimFormComponent } from "@features/scrims/components/scrim-form/scrim-form.component";
import { ScrimCreateRequestDto } from "@features/scrims/dto/scrim-create-request.dto";
import { scrimErrorCode } from "@features/scrims/models/scrim-error";
import { ScrimsService } from "@features/scrims/services/scrims.service";
import { NbCardModule } from "@nebular/theme";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom } from "rxjs";

/** A coach may post for the team, but does not commit it to a match. */
const LEADERS = ["captain", "manager"];

/** Form a captain or a manager fills in to propose a scrim. */
@Component({
    standalone: true,
    selector: "lol-scrim-create",
    imports: [NbCardModule, SkeletonTextComponent, ScrimFormComponent],
    templateUrl: "./scrim-create.component.html",
    styleUrl: "./scrim-create.component.scss",
})
export class ScrimCreateComponent {
    protected readonly saving = signal(false);
    protected readonly errorCode = signal<string | null>(null);

    /** Teams the visitor leads. */
    protected readonly teams = resource({
        params: () => this.membership.playerPublicId() ?? undefined,
        loader: async () =>
            (await firstValueFrom(this.postableTeams.listPostable())).filter((team) => LEADERS.includes(team.rank)),
    });

    protected readonly pending = computed(() => this.membership.loading() || ResourceUtils.isPending(this.teams));

    private readonly membership = inject(GameMembershipStore);
    private readonly postableTeams = inject(PostableTeamsService);
    private readonly router = inject(Router);
    private readonly scrims = inject(ScrimsService);

    protected async onPropose(request: ScrimCreateRequestDto): Promise<void> {
        this.saving.set(true);
        this.errorCode.set(null);
        try {
            const scrim = await firstValueFrom(this.scrims.create(request));
            await this.router.navigate([`${LOL_GAME_URL}/scrims`, scrim.summary.publicId]);
        } catch (error: unknown) {
            this.errorCode.set(scrimErrorCode(error));
        } finally {
            this.saving.set(false);
        }
    }
}
