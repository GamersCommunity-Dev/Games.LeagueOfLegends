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

    it("shows a team as the server describes it, its logo whole", async () => {
        const card = load(`/teams/${ID}`);
        const request = http.expectOne(`${API}/LinkCards/actions/Get`);
        expect(request.request.body).toEqual({ path: `/teams/${ID}` });
        request.flush({
            kind: { en: "Team" },
            title: "Night Shift",
            suffix: "#0001",
            imageUrl: "https://lol.example/4-2.webp",
            lineHtml: "<p>Flex <strong>&amp;</strong> Clash</p>",
            facts: [{ en: "Average rank Platinum", fr: "Rang moyen Platinum" }],
        });

        const { title, line, facts, visual } = await card;
        expect(title).toBe("Night Shift");
        expect(line).toEqual([{ text: "Flex " }, { text: "&", bold: true }, { text: " Clash" }]);
        expect(facts).toEqual(["Average rank Platinum"]);
        expect(visual).toEqual({ kind: "image", url: "https://lol.example/4-2.webp", shape: "plain" });
    });

    it("titles a scrim in the language of the reader", async () => {
        const card = load(`/scrims/${ID}`);
        http.expectOne(`${API}/LinkCards/actions/Get`).flush({
            kind: { en: "Scrim" },
            title: "Night Shift",
            localizedTitle: { en: "Night Shift is looking for an opponent", fr: "Night Shift cherche un adversaire" },
            date: { at: "2027-01-04T20:00:00Z" },
            facts: [],
        });

        const { title, visual } = await card;
        expect(title).toBe("Night Shift is looking for an opponent");
        expect(visual.kind).toBe("date");
    });
});
