import { Component, computed, inject, resource, signal } from "@angular/core";
import { Router } from "@angular/router";
import { SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { GameMembershipStore } from "@core/stores/game-membership.store";
import { PlayersService } from "@features/players/services/players.service";
import { TeamCreateFormComponent } from "@features/teams/components/team-create-form/team-create-form.component";
import { TeamCreateRequestDto } from "@features/teams/dto/team-create-request.dto";
import { TeamsService } from "@features/teams/services/teams.service";
import { NbButtonModule, NbCardModule, NbToastrService } from "@nebular/theme";
import { CreateSheetWallComponent } from "@shared/components/create-sheet-wall/create-sheet-wall.component";
import { ResourceUtils } from "@shared/utils/resource.utils";
import { firstValueFrom } from "rxjs";

/** Founding a team has its own address, so every entry point leads to the same place. */
@Component({
    standalone: true,
    selector: "lol-team-create",
    imports: [NbButtonModule, NbCardModule, SkeletonTextComponent, CreateSheetWallComponent, TeamCreateFormComponent],
    templateUrl: "./team-create.component.html",
    styleUrl: "./team-create.component.scss",
})
export class TeamCreateComponent {
    protected readonly membership = inject(GameMembershipStore);

    protected readonly sheetWallMessage = $localize`:@@lol.team.directory.sheetWall:Create your player profile to found a team or apply to one.`;

    protected readonly saving = signal(false);
    protected readonly errorCode = signal<string | null>(null);

    protected readonly loading = computed(() => this.membership.loading() || ResourceUtils.isPending(this.mySheet));

    /** Only shown in the preview: without it the team can still be founded. */
    protected readonly regionCode = computed(() =>
        this.mySheet.hasValue() ? (this.mySheet.value().region?.code ?? null) : null,
    );

    private readonly mySheet = resource({
        params: () => this.membership.playerPublicId() ?? undefined,
        loader: ({ params }) => firstValueFrom(this.players.getByPublicId(params)),
    });

    private readonly players = inject(PlayersService);
    private readonly teams = inject(TeamsService);
    private readonly router = inject(Router);
    private readonly toastr = inject(NbToastrService);

    protected async onCreate(request: TeamCreateRequestDto): Promise<void> {
        this.saving.set(true);
        this.errorCode.set(null);
        try {
            const sheet = await firstValueFrom(this.teams.create(request));
            this.toastr.success(
                $localize`:@@lol.team.create.doneHint:Players can now apply to join it.`,
                $localize`:@@lol.team.create.done:Your team is founded`,
            );
            // The form is done with: going back must not offer to found the same team again.
            await this.router.navigate([`${LOL_GAME_URL}/teams`, sheet.publicId], { replaceUrl: true });
        } catch (err: unknown) {
            this.errorCode.set((err as { error?: { Code?: string } })?.error?.Code ?? "UNKNOWN");
        } finally {
            this.saving.set(false);
        }
    }
}
