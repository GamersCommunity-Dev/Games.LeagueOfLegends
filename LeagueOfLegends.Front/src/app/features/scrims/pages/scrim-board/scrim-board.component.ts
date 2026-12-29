import { Component, computed, inject, resource } from "@angular/core";
import { toSignal } from "@angular/core/rxjs-interop";
import { FormsModule } from "@angular/forms";
import { ActivatedRoute, ParamMap, Router, RouterLink } from "@angular/router";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { PlayersService } from "@features/players/services/players.service";
import { ScrimCardComponent } from "@features/scrims/components/scrim-card/scrim-card.component";
import { ScrimCriteria, TIER_ORDER, matchesScrim } from "@features/scrims/models/scrim-filter";
import { ScrimsService } from "@features/scrims/services/scrims.service";
import {
    NbButtonModule,
    NbCardModule,
    NbFormFieldModule,
    NbIconModule,
    NbInputModule,
    NbSelectModule,
} from "@nebular/theme";
import { RankEmblemComponent } from "@shared/components/rank-emblem/rank-emblem.component";
import { GameTermPipe } from "@shared/pipes/game-term.pipe";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom } from "rxjs";

type ScrimScope = "open" | "mine";

function readTier(value: string | null): string | null {
    return value !== null && TIER_ORDER.includes(value) ? value : null;
}

function readTime(value: string | null): string | null {
    return value !== null && /^([01]\d|2[0-3]):[0-5]\d$/.test(value) ? value : null;
}

/**
 * Search of the teams looking for an opponent, and the scrims of the visitor's teams. The URL holds
 * the criteria, as on the search page.
 */
@Component({
    standalone: true,
    selector: "lol-scrim-board",
    imports: [
        FormsModule,
        RouterLink,
        NbButtonModule,
        NbCardModule,
        NbFormFieldModule,
        NbIconModule,
        NbInputModule,
        NbSelectModule,
        SkeletonComponent,
        GameTermPipe,
        RankEmblemComponent,
        ScrimCardComponent,
    ],
    templateUrl: "./scrim-board.component.html",
    styleUrl: "./scrim-board.component.scss",
})
export class ScrimBoardComponent {
    protected readonly membership = inject(GameMembershipStore);

    protected readonly tabsLabel = $localize`:@@lol.scrim.board.tabsLabel:Scrims shown`;
    protected readonly proposeLink = `${LOL_GAME_URL}/scrims/new`;
    protected readonly tiers = TIER_ORDER;
    protected readonly placeholders = [0, 1, 2];

    protected readonly open = resource({
        params: () => (this.membership.loading() ? undefined : { player: this.membership.playerPublicId() }),
        loader: () => firstValueFrom(this.scrims.search()),
    });

    protected readonly mine = resource({
        params: () => this.membership.playerPublicId() ?? undefined,
        loader: () => firstValueFrom(this.scrims.listMine()),
    });

    /** Nebular drops a value written before its option exists. */
    protected readonly options = resource({ loader: () => firstValueFrom(this.players.options()) });

    protected readonly scope = computed<ScrimScope>(() =>
        this.queryParams()?.get("view") === "mine" && this.membership.playerPublicId() ? "mine" : "open",
    );
    protected readonly criteria = computed(() => this.readCriteria(this.queryParams()));
    protected readonly hasFilters = computed(() => Object.values(this.criteria()).some((value) => value !== null));

    protected readonly pending = computed(() =>
        this.scope() === "mine"
            ? ResourceUtils.isPending(this.mine)
            : this.membership.loading() || ResourceUtils.isPending(this.open),
    );
    protected readonly failed = computed(() => (this.scope() === "mine" ? this.mine : this.open).status() === "error");
    protected readonly mineCount = computed(() => (this.mine.hasValue() ? this.mine.value().length : 0));

    /** Those that already concern the visitor's teams are in the other tab. */
    protected readonly shown = computed(() => {
        if (this.scope() === "mine") {
            return this.mine.hasValue() ? this.mine.value() : [];
        }
        const criteria = this.criteria();
        return (this.open.hasValue() ? this.open.value() : []).filter(
            (scrim) => !scrim.canManage && !scrim.viewerRequested && matchesScrim(scrim, criteria),
        );
    });

    private readonly players = inject(PlayersService);
    private readonly route = inject(ActivatedRoute);
    private readonly router = inject(Router);
    private readonly scrims = inject(ScrimsService);
    private readonly queryParams = toSignal(this.route.queryParamMap);

    protected setScope(scope: ScrimScope): void {
        this.patch({ view: scope === "mine" ? "mine" : null });
    }

    protected setRegion(region: string | null): void {
        this.patch({ region });
    }

    /** Both levels stay in order: the one just picked wins. */
    protected setMinTier(min: string | null): void {
        const max = this.criteria().maxTier;
        const crossed = min !== null && max !== null && TIER_ORDER.indexOf(min) > TIER_ORDER.indexOf(max);
        this.patch(crossed ? { min, max: min } : { min });
    }

    protected setMaxTier(max: string | null): void {
        const min = this.criteria().minTier;
        const crossed = min !== null && max !== null && TIER_ORDER.indexOf(min) > TIER_ORDER.indexOf(max);
        this.patch(crossed ? { min: max, max } : { max });
    }

    protected setFrom(from: string): void {
        this.patch({ from: from || null });
    }

    protected setTo(to: string): void {
        this.patch({ to: to || null });
    }

    protected clearFilters(): void {
        this.patch({ region: null, min: null, max: null, from: null, to: null });
    }

    private readCriteria(params: ParamMap | undefined): ScrimCriteria {
        return {
            region: params?.get("region") || null,
            minTier: readTier(params?.get("min") ?? null),
            maxTier: readTier(params?.get("max") ?? null),
            from: readTime(params?.get("from") ?? null),
            to: readTime(params?.get("to") ?? null),
        };
    }

    private patch(queryParams: Record<string, string | null>): void {
        void this.router.navigate([], {
            relativeTo: this.route,
            queryParams,
            queryParamsHandling: "merge",
            replaceUrl: true,
        });
    }
}
