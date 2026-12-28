import { Component, computed, inject, resource, signal } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { Router } from "@angular/router";
import { SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { PostableTeamsService } from "@features/lfg/services/postable-teams.service";
import { ScrimFormComponent } from "@features/scrims/components/scrim-form/scrim-form.component";
import { ScrimListComponent } from "@features/scrims/components/scrim-list/scrim-list.component";
import { ScrimCreateRequestDto } from "@features/scrims/dto/scrim-create-request.dto";
import { scrimErrorCode } from "@features/scrims/models/scrim-error";
import { ScrimsService } from "@features/scrims/services/scrims.service";
import { NbCardModule, NbSelectModule } from "@nebular/theme";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom } from "rxjs";

/** A coach may post for the team, but does not commit it to a match. */
const LEADERS = ["captain", "manager"];

/** Teams looking for an opponent, the scrims of the visitor's teams, and the form to propose one. */
@Component({
    standalone: true,
    selector: "lol-scrim-board",
    imports: [
        FormsModule,
        NbCardModule,
        NbSelectModule,
        SkeletonTextComponent,
        GameTermPipe,
        ScrimFormComponent,
        ScrimListComponent,
    ],
    templateUrl: "./scrim-board.component.html",
    styleUrl: "./scrim-board.component.scss",
})
export class ScrimBoardComponent {
    protected readonly membership = inject(GameMembershipStore);

    protected readonly noneOpen = $localize`:@@lol.scrim.board.noneOpen:No team is looking for an opponent at the moment.`;
    protected readonly noneMine = $localize`:@@lol.scrim.board.noneMine:Your teams have no scrim planned.`;

    protected readonly saving = signal(false);
    protected readonly errorCode = signal<string | null>(null);

    /** Region code. Empty for all of them. */
    protected readonly region = signal("");

    protected readonly open = resource({
        params: () => (this.membership.loading() ? undefined : { player: this.membership.playerPublicId() }),
        loader: () => firstValueFrom(this.scrims.search()),
    });

    /** Scrims of the visitor's teams, and the teams they lead. */
    protected readonly mine = resource({
        params: () => this.membership.playerPublicId() ?? undefined,
        loader: async () => {
            const [scrims, teams] = await Promise.all([
                firstValueFrom(this.scrims.listMine()),
                firstValueFrom(this.postableTeams.listPostable()),
            ]);
            return { scrims, teams: teams.filter((team) => LEADERS.includes(team.rank)) };
        },
    });

    protected readonly openPending = computed(() => this.membership.loading() || ResourceUtils.isPending(this.open));
    protected readonly minePending = computed(() => ResourceUtils.isPending(this.mine));

    /** Those that already concern the visitor's teams are in the list above. */
    protected readonly others = computed(() =>
        (this.open.hasValue() ? this.open.value() : []).filter((scrim) => !scrim.canManage && !scrim.viewerRequested),
    );

    protected readonly regions = computed(() => {
        const codes = this.others().map((scrim) => scrim.host.regionCode);
        return [...new Set(codes.filter((code) => code !== null))].sort();
    });

    protected readonly shown = computed(() => {
        const region = this.region();
        return region ? this.others().filter((scrim) => scrim.host.regionCode === region) : this.others();
    });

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
