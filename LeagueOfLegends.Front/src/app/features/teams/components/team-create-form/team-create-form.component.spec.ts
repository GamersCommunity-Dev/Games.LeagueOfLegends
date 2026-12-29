import { importProvidersFrom } from "@angular/core";
import { ComponentFixture, TestBed } from "@angular/core/testing";
import { TeamCreateRequestDto } from "@features/teams/dto/team-create-request.dto";
import { NbThemeModule } from "@nebular/theme";
import { TeamCreateFormComponent } from "./team-create-form.component";

describe("TeamCreateFormComponent", () => {
    let fixture: ComponentFixture<TeamCreateFormComponent>;
    let element: HTMLElement;
    let created: TeamCreateRequestDto[];

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [importProvidersFrom(NbThemeModule.forRoot())] });
        fixture = TestBed.createComponent(TeamCreateFormComponent);
        element = fixture.nativeElement;
        created = [];
        fixture.componentInstance.create.subscribe((request) => created.push(request));
        fixture.detectChanges();
    });

    function fill(name: string, tag = ""): HTMLButtonElement {
        for (const [id, value] of [
            ["team-entitled", name],
            ["team-tag", tag],
        ]) {
            const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
            input.value = value!;
            input.dispatchEvent(new Event("input"));
        }
        fixture.detectChanges();
        return element.querySelector<HTMLButtonElement>("button[type=submit]")!;
    }

    it("only needs a name", () => {
        fill("  Night Shift ").click();

        expect(created).toEqual([{ entitled: "Night Shift", tag: null, sentence: null, crest: null }]);
    });

    it("sends the picked crest", () => {
        const submit = fill("Night Shift");
        const picker = element.querySelector("lol-team-crest-picker")!;
        const pick = (group: string, index: number): void => {
            picker.querySelectorAll<HTMLButtonElement>(`${group} .crest-picker__choice`)[index]!.click();
            fixture.detectChanges();
        };

        pick(".crest-picker__emblems", 2);
        pick(".crest-picker__colors", 3);
        submit.click();

        expect(created[0]!.crest).toEqual({ emblem: 3, color: 4 });
    });

    it("refuses the names and tags the server would refuse", () => {
        expect(fill(" ab ").disabled).toBeTrue();
        expect(fill("abc").disabled).toBeFalse();
        expect(fill("abc", "N").disabled).toBeTrue();
        expect(fill("abc", "N-S").disabled).toBeTrue();
        expect(fill("abc", "NS1").disabled).toBeFalse();
    });
});
