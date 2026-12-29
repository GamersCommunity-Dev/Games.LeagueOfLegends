/// <reference types="@angular/localize" />

import { formatDate } from "@angular/common";
import { inject, LOCALE_ID } from "@angular/core";
import { PlayerRank } from "@features/players/models/player-rank.model";
import { PlayersService } from "@features/players/services/players.service";
import { ScrimsService } from "@features/scrims/services/scrims.service";
import { TeamsService } from "@features/teams/services/teams.service";
import { GC_ENVIRONMENT } from "@gamerscommunity-dev/gc-sdk";
import { GameLinkCardMatch, GameLinkCards, richHtmlToParts } from "@gamerscommunity-dev/gc-ui";
import { teamCrestUrl } from "@shared/components/team-crest/team-crest-url";
import { gameTerm } from "@shared/pipes/game-term.pipe";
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
        PlayersService,
        TeamsService,
        ScrimsService,
    ],
    match: (path): GameLinkCardMatch | null => {
        const [, page, publicId] = PAGE.exec(path) ?? [];
        switch (page?.toLowerCase()) {
            case "players":
                return { type: $localize`:@@lol.card.player:Player sheet`, load: () => playerCard(publicId) };
            case "teams":
                return { type: $localize`:@@lol.card.team:Team`, load: () => teamCard(publicId) };
            case "scrims":
                return { type: $localize`:@@lol.card.scrim:Scrim`, load: () => scrimCard(publicId) };
            default:
                return null;
        }
    },
};

async function playerCard(publicId: string): CardContent {
    const sheet = await firstValueFrom(inject(PlayersService).getByPublicId(publicId));

    return {
        title: sheet.nickname,
        suffix: sheet.discriminator ? `#${sheet.discriminator}` : undefined,
        visual: { kind: "image", url: sheet.avatarUrl, shape: "circle" },
        line: sheet.riotId ?? undefined,
        facts: [
            sheet.solo ? $localize`:@@lol.card.solo:Solo ${rankLabel(sheet.solo)}:rank:` : "",
            sheet.flex ? $localize`:@@lol.card.flex:Flex ${rankLabel(sheet.flex)}:rank:` : "",
            gameTerm(sheet.primaryLane?.code),
            gameTerm(sheet.region?.code),
        ].filter(Boolean),
    };
}

function rankLabel(rank: PlayerRank): string {
    return [gameTerm(rank.tier), gameTerm(rank.division)].filter(Boolean).join(" ");
}

async function teamCard(publicId: string): CardContent {
    const team = await firstValueFrom(inject(TeamsService).getByPublicId(publicId));
    const tier = team.averageTier();

    return {
        title: team.entitled,
        suffix: `#${team.discriminator}`,
        visual: { kind: "image", url: team.crest ? teamCrestUrl(team.crest) : "", shape: "plain" },
        line: richHtmlToParts(team.sentence),
        facts: [
            tier ? $localize`:@@lol.card.averageRank:Average rank ${gameTerm(tier)}:rank:` : "",
            team.tag ?? "",
            gameTerm(team.regionCode),
            team.playerSlotCount === 1
                ? $localize`:@@lol.card.players.one:1 player`
                : $localize`:@@lol.card.players.many:${team.playerSlotCount}:count: players`,
        ].filter(Boolean),
    };
}

async function scrimCard(publicId: string): CardContent {
    const locale = inject(LOCALE_ID);
    const { summary } = await firstValueFrom(inject(ScrimsService).getByPublicId(publicId));
    const when = `${formatDate(summary.begin, "EEEE d MMMM", locale)}, ${formatDate(summary.begin, "shortTime", locale)}`;

    return {
        title: summary.title(),
        visual: { kind: "date", date: summary.begin },
        line: when,
        facts: [summary.formatLabel(), summary.host.levelLabel()],
    };
}
