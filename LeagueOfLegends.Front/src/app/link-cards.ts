/// <reference types="@angular/localize" />

import { inject, LOCALE_ID } from "@angular/core";
import { PageCardsService } from "@features/link-cards/services/page-cards.service";
import { GC_ENVIRONMENT } from "@gamerscommunity-dev/gc-sdk";
import { GameLinkCardMatch, GameLinkCards, PageCardLook } from "@gamerscommunity-dev/gc-ui";
import { environment } from "environments/environment";
import { firstValueFrom } from "rxjs";

type CardContent = ReturnType<GameLinkCardMatch["load"]>;

const PAGE = /^\/(players|teams|scrims)\/([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})$/i;

/**
 * Pages of the game shown as cards in every chat of the site. The shell loads this module by its name without opening
 * the game, so it brings the services it needs.
 */
export const linkCards: GameLinkCards = {
    providers: [
        // gc-sdk is not shared with the shell: its own token would not be found here.
        {
            provide: GC_ENVIRONMENT,
            useValue: { apiUrl: environment.apiUrl, assetsBaseUrl: environment.assetsBaseUrl },
        },
        PageCardsService,
    ],
    match: (path): GameLinkCardMatch | null => {
        const [, page] = PAGE.exec(path) ?? [];
        switch (page?.toLowerCase()) {
            case "players":
                return { type: $localize`:@@lol.card.player:Player sheet`, load: () => readCard(path) };
            case "teams":
                return { type: $localize`:@@lol.card.team:Team`, load: () => readCard(path, { shape: "plain" }) };
            case "scrims":
                return { type: $localize`:@@lol.card.scrim:Scrim`, load: () => readCard(path) };
            default:
                return null;
        }
    },
};

/** Described by the server, which gives the same cards to Discord. */
async function readCard(path: string, look?: PageCardLook): CardContent {
    const locale = inject(LOCALE_ID);
    return (await firstValueFrom(inject(PageCardsService).getByPath(path))).toLinkCard(locale, look);
}
