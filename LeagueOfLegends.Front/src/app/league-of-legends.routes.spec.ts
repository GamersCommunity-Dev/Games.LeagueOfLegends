import { Route } from "@angular/router";
import { leagueOfLegendsRoutes } from "./league-of-legends.routes";

describe("leagueOfLegendsRoutes", () => {
    const children = leagueOfLegendsRoutes[0]?.children ?? [];

    function child(path: string): Route | undefined {
        return children.find((entry) => entry.path === path);
    }

    it("mounts the remote kernel on the game root", () => {
        expect(leagueOfLegendsRoutes[0]?.providers?.length).toBeGreaterThan(0);
        expect(child("")?.component).toBeTruthy();
    });

    it("keeps the sheet and search entry points, and folds the team directory into search", () => {
        expect(child("sheet")?.loadComponent).toBeTruthy();
        expect(child("players/:publicId")?.loadComponent).toBeTruthy();
        expect(child("search")?.loadComponent).toBeTruthy();
        expect(child("teams")?.redirectTo).toBeTruthy();
        expect(child("teams")?.pathMatch).toBe("full");
        expect(child("teams/:publicId")?.loadComponent).toBeTruthy();
    });

    it("matches the founding page before the team sheets", () => {
        const paths = children.map((entry) => entry.path);
        expect(child("teams/new")?.loadComponent).toBeTruthy();
        expect(paths.indexOf("teams/new")).toBeLessThan(paths.indexOf("teams/:publicId"));
    });

    it("opens the scrims, the form to propose one and their sheet", () => {
        const paths = children.map((entry) => entry.path);
        expect(child("scrims")?.loadComponent).toBeTruthy();
        expect(child("scrims/new")?.loadComponent).toBeTruthy();
        expect(child("scrims/:publicId")?.loadComponent).toBeTruthy();
        expect(paths.indexOf("scrims/new")).toBeLessThan(paths.indexOf("scrims/:publicId"));
    });
});
