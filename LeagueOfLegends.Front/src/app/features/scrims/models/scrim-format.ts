export interface ScrimFormat {
    value: string;
    label: string;
}

export const SCRIM_FORMATS: ScrimFormat[] = [
    { value: "bo1", label: $localize`:@@lol.scrim.format.bo1:One game` },
    { value: "bo3", label: $localize`:@@lol.scrim.format.bo3:Best of three` },
    { value: "bo5", label: $localize`:@@lol.scrim.format.bo5:Best of five` },
];

export function scrimFormatLabel(value: string): string {
    return SCRIM_FORMATS.find((format) => format.value === value)?.label ?? value;
}
