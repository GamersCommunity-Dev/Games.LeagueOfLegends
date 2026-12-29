import { importProvidersFrom } from "@angular/core";
import { ComponentFixture, TestBed } from "@angular/core/testing";
import { LOL_GAME_URL } from "@core/constants/game.constants";
import { PlatformGame, PlatformGamesService } from "@core/services/platform-games.service";
import { TeamSheet } from "@features/teams/models/team-sheet.model";
import { NbThemeModule } from "@nebular/theme";
import { TeamCrest } from "@shared/models/team-crest";
import { Observable, of } from "rxjs";
import { TeamHeroComponent } from "./team-hero.component";

describe("TeamHeroComponent", () => {
    async function render(crest: TeamCrest | null): Promise<HTMLElement> {
        const games: PlatformGame[] = [
            {
                id: 1,
                url: LOL_GAME_URL,
                title: "League of Legends",
                iconUrl: "data:image/gif;base64,R0lGODlhAQABAAAAACw=",
                playerPublicId: null,
                available: true,
            },
        ];
        TestBed.configureTestingModule({
            providers: [
                importProvidersFrom(NbThemeModule.forRoot()),
                { provide: PlatformGamesService, useValue: { list: (): Observable<PlatformGame[]> => of(games) } },
            ],
        });
        const fixture: ComponentFixture<TeamHeroComponent> = TestBed.createComponent(TeamHeroComponent);
        fixture.componentRef.setInput(
            "team",
            TeamSheet.fromDto({
                publicId: "team-1",
                entitled: "Night Shift",
                discriminator: "0001",
                tag: "NS",
                crest,
                creationDate: "2026-10-12T00:00:00Z",
                memberCount: 1,
                playerSlotCount: 1,
                members: [],
            }),
        );
        fixture.detectChanges();
        await fixture.whenStable();
        fixture.detectChanges();
        return fixture.nativeElement;
    }

    it("shows the crest instead of the tag", async () => {
        const element = await render({ emblem: 3, color: 4 });

        expect(element.querySelector("lol-team-crest")).not.toBeNull();
        expect(element.querySelector(".team-hero__tag")).toBeNull();
    });

    it("falls back to the tag without a crest", async () => {
        const element = await render(null);

        expect(element.querySelector("lol-team-crest")).toBeNull();
        expect(element.querySelector(".team-hero__tag")?.textContent).toBe("NS");
    });

    it("shows the logo of the game", async () => {
        const element = await render(null);

        expect(element.querySelector(".team-hero__game-icon")?.getAttribute("src")).toContain("data:image/gif");
    });
});
