import { importProvidersFrom } from "@angular/core";
import { ComponentFixture, TestBed } from "@angular/core/testing";
import { ScrimViewerTeam } from "@features/scrims/models/scrim-viewer-team.model";
import { NbThemeModule } from "@nebular/theme";
import { ScrimAskComponent } from "./scrim-ask.component";

describe("ScrimAskComponent", () => {
    let fixture: ComponentFixture<ScrimAskComponent>;

    function render(...teams: ScrimViewerTeam[]): HTMLButtonElement[] {
        TestBed.configureTestingModule({ providers: [importProvidersFrom(NbThemeModule.forRoot())] });
        fixture = TestBed.createComponent(ScrimAskComponent);
        fixture.componentRef.setInput("host", "Nightfall");
        fixture.componentRef.setInput("teams", teams);
        fixture.detectChanges();
        return [...(fixture.nativeElement as HTMLElement).querySelectorAll("button")];
    }

    it("asks with the chosen team, and takes back the request of another", () => {
        const asked: string[] = [];
        const takenBack: string[] = [];
        const buttons = render(
            new ScrimViewerTeam("free", "Free", false, null, false),
            new ScrimViewerTeam("waiting", "Waiting", false, "request", false),
        );
        fixture.componentInstance.ask.subscribe((team) => asked.push(team));
        fixture.componentInstance.takeBack.subscribe((request) => takenBack.push(request));
        buttons.forEach((button) => button.click());

        expect(asked).toEqual(["free"]);
        expect(takenBack).toEqual(["request"]);
    });

    it("offers nothing to a team that is booked or declined", () => {
        expect(
            render(
                new ScrimViewerTeam("busy", "Busy", true, null, false),
                new ScrimViewerTeam("declined", "Declined", false, "request", true),
            ),
        ).toEqual([]);
    });
});
