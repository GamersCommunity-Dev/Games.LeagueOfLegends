import { ApplicationConfig, importProvidersFrom, provideZoneChangeDetection } from "@angular/core";
import { provideRouter, withComponentInputBinding } from "@angular/router";
import { provideHttpClient } from "@angular/common/http";
import { provideGameRemoteKernel } from "@gamerscommunity-dev/gc-sdk";
import { LOL_GAME_ID, LOL_GAME_URL } from "@core/constants/game.constants";
import { PlayersService } from "@features/players/services/players.service";
import { NbToastrModule } from "@nebular/theme";
import { environment } from "../environments/environment";
import { routes } from "./app.routes";
import { linkCards } from "./link-cards";
import { providePlaygroundLinkCards, providePlaygroundUi } from "@gamerscommunity-dev/gc-playground/ui";

export const appConfig: ApplicationConfig = {
    providers: [
        provideZoneChangeDetection({ eventCoalescing: true }),
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        provideGameRemoteKernel({
            environment: {
                apiUrl: environment.apiUrl,
                assetsBaseUrl: environment.assetsBaseUrl,
            },
            membership: {
                gameId: LOL_GAME_ID,
                gameUrl: LOL_GAME_URL,
                apiSegment: "leagueoflegends",
            },
            playerSheetApi: PlayersService,
        }),
        // Required next to the kernel: GAME_PLAYER_SHEET_API is useExisting → PlayersService.
        PlayersService,
        providePlaygroundUi("cosmic"),
        providePlaygroundLinkCards({ title: "League of Legends", url: LOL_GAME_URL, cards: linkCards }),
        // The Platform shell provides the toasts once federated.
        importProvidersFrom(NbToastrModule.forRoot()),
    ],
};
