import { provideHttpClient } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { createEnvironmentInjector, EnvironmentInjector, runInInjectionContext } from "@angular/core";
import { TestBed } from "@angular/core/testing";
import { GameLinkCardMatch } from "@gamerscommunity-dev/gc-ui";
import { environment } from "environments/environment";
import { linkCards } from "./link-cards";

describe("linkCards", () => {
    const ID = "0f8fad5b-d9cb-469f-a165-70867728950e";
    const API = `${environment.apiUrl}/leagueoflegends`;
    let http: HttpTestingController;

    beforeEach(() => {
        // Like in the shell: nothing but HTTP comes from the host.
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
    });

    function load(path: string): ReturnType<GameLinkCardMatch["load"]> {
        const injector = createEnvironmentInjector(linkCards.providers, TestBed.inject(EnvironmentInjector));
        return runInInjectionContext(injector, () => linkCards.match(path)!.load());
    }

    it("knows the sheets, not the other pages", () => {
        expect(linkCards.match(`/teams/${ID}`)?.type).toBe("Team");
        expect(linkCards.match(`/players/${ID}`)?.type).toBe("Player sheet");
        expect(linkCards.match(`/scrims/${ID}`)?.type).toBe("Scrim");
        expect(linkCards.match("/teams/new")).toBeNull();
        expect(linkCards.match(`/teams/${ID}/other`)).toBeNull();
    });

    it("sums up a team with its logo and its presentation as plain text", async () => {
        const card = load(`/teams/${ID}`);
        http.expectOne(`${API}/Teams/${ID}`).flush({
            publicId: ID,
            entitled: "Night Shift",
            discriminator: "0001",
            tag: "NS",
            sentence: "<p>Flex <strong>&amp;</strong> Clash</p>",
            crest: { emblem: 4, color: 2 },
            creationDate: "2026-10-12T00:00:00Z",
            memberCount: 6,
            playerSlotCount: 5,
            members: [],
        });

        const { title, suffix, line, facts, visual } = await card;
        expect([title, suffix, line]).toEqual(["Night Shift", "#0001", "Flex & Clash"]);
        expect(facts).toEqual(["NS", "5 players"]);
        expect(visual.kind === "image" && visual.url).toContain("/lol-crests/4-2.webp");
    });

    it("sums up a scrim with the level of its host", async () => {
        const card = load(`/scrims/${ID}`);
        http.expectOne(`${API}/Scrims/${ID}`).flush({
            summary: {
                publicId: ID,
                begin: "2027-01-04T20:00:00Z",
                end: "2027-01-04T22:00:00Z",
                format: "bo3",
                host: { publicId: ID, entitled: "Night Shift", discriminator: "0001", averageTier: "gold", lineUp: [] },
                canManage: false,
                pendingRequestCount: 0,
                viewerRequested: false,
            },
            requests: [],
            viewerTeams: [],
            canWithdraw: false,
        });

        const { title, facts, visual } = await card;
        expect(title).toBe("Night Shift is looking for an opponent");
        expect(facts?.[1]).toBe("Gold");
        expect(visual.kind).toBe("date");
    });
});
