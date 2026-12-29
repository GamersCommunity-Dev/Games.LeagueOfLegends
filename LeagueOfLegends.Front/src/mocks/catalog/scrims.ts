import { ScrimCreateRequestDto } from "@features/scrims/dto/scrim-create-request.dto";
import { ScrimRequestCreateRequestDto } from "@features/scrims/dto/scrim-request-create-request.dto";
import { ScrimRequestReviewRequestDto } from "@features/scrims/dto/scrim-request-review-request.dto";
import { ScrimSummaryDto } from "@features/scrims/dto/scrim-summary.dto";
import { ScrimTeamDto } from "@features/scrims/dto/scrim-team.dto";
import { ScrimDto } from "@features/scrims/dto/scrim.dto";
import { TeamSheetDto } from "@features/teams/dto/team-sheet.dto";
import { mockUuid } from "./ids";
import {
    EMBERLANE_TEAM_PUBLIC_ID,
    FROSTBYTE_TEAM_PUBLIC_ID,
    IRON_CIRCUIT_TEAM_PUBLIC_ID,
    mockTeamSheets,
    SILENT_WARD_TEAM_PUBLIC_ID,
    TEAM_PUBLIC_ID,
} from "./orgs";
import { PLAYER_PUBLIC_ID } from "./players";

/** A scrim before it is told from the visitor's point of view. Teams are public ids. */
interface MockScrim {
    publicId: string;
    host: string;
    opponent: string | null;
    begin: Date;
    end: Date;
    format: string;
    requests: { publicId: string; team: string; refused: boolean }[];
}

function scrim(
    host: string,
    slot: { inDays: number; hour: number; hours: number },
    format: string,
    requests: string[] = [],
    opponent: string | null = null,
): MockScrim {
    const begin = new Date();
    begin.setDate(begin.getDate() + slot.inDays);
    begin.setHours(slot.hour, 30, 0, 0);
    const publicId = mockUuid(`lol:scrim:${host}:${slot.inDays}`);
    return {
        publicId,
        host,
        opponent,
        begin,
        end: new Date(begin.getTime() + slot.hours * 3_600_000),
        format,
        requests: requests.map((team) => ({ publicId: mockUuid(`${publicId}:${team}`), team, refused: false })),
    };
}

let scrims: MockScrim[] = [
    scrim(IRON_CIRCUIT_TEAM_PUBLIC_ID, { inDays: 2, hour: 20, hours: 2 }, "bo3"),
    scrim(TEAM_PUBLIC_ID, { inDays: 3, hour: 20, hours: 3 }, "bo3", [
        SILENT_WARD_TEAM_PUBLIC_ID,
        EMBERLANE_TEAM_PUBLIC_ID,
    ]),
    scrim(SILENT_WARD_TEAM_PUBLIC_ID, { inDays: 3, hour: 21, hours: 2 }, "bo1", [TEAM_PUBLIC_ID]),
    scrim(EMBERLANE_TEAM_PUBLIC_ID, { inDays: 5, hour: 15, hours: 4 }, "bo5"),
    scrim(FROSTBYTE_TEAM_PUBLIC_ID, { inDays: 6, hour: 21, hours: 2 }, "bo3", [], TEAM_PUBLIC_ID),
];

function sheetOf(team: string): TeamSheetDto {
    return mockTeamSheets.find((sheet) => sheet.publicId === team) ?? mockTeamSheets[0];
}

/** The visitor is its captain or its manager. */
function isLed(team: string | null): boolean {
    return (sheetOf(team ?? "").members ?? []).some(
        (member) =>
            sheetOf(team ?? "").publicId === team &&
            member.playerPublicId === PLAYER_PUBLIC_ID &&
            (member.rank === "captain" || member.rank === "manager"),
    );
}

function teamDto(team: string): ScrimTeamDto {
    const sheet = sheetOf(team);
    const mains = (sheet.members ?? []).filter((member) => member.rosterKind === "main");
    return {
        publicId: sheet.publicId,
        entitled: sheet.entitled,
        discriminator: sheet.discriminator,
        tag: sheet.tag,
        crest: sheet.crest,
        regionCode: sheet.regionCode,
        // Mock rosters stay within a tier or so: anybody in the middle tells the average.
        averageTier: mains[Math.floor(mains.length / 2)]?.solo?.tier ?? null,
        lineUp: mains.map((member) => ({
            playerPublicId: member.playerPublicId,
            nickname: member.nickname,
            laneCode: member.laneCode,
            soloTier: member.solo?.tier ?? null,
        })),
    };
}

function toSummary(item: MockScrim): ScrimSummaryDto {
    const canManage = isLed(item.host);
    const pending = item.requests.filter((request) => !request.refused);
    return {
        publicId: item.publicId,
        begin: item.begin.toISOString(),
        end: item.end.toISOString(),
        format: item.format,
        host: teamDto(item.host),
        opponent: item.opponent ? teamDto(item.opponent) : null,
        canManage,
        pendingRequestCount: canManage ? pending.length : 0,
        viewerRequested: pending.some((request) => isLed(request.team)),
    };
}

function sameTime(left: MockScrim, right: MockScrim): boolean {
    return left.publicId !== right.publicId && left.begin < right.end && left.end > right.begin;
}

function plays(item: MockScrim, team: string): boolean {
    return item.opponent !== null && (item.host === team || item.opponent === team);
}

function toDto(item: MockScrim): ScrimDto {
    const summary = toSummary(item);
    return {
        summary,
        requests: summary.canManage
            ? item.requests
                  .filter((request) => !request.refused)
                  .map((request) => ({ publicId: request.publicId, team: teamDto(request.team) }))
            : [],
        viewerTeams: mockTeamSheets
            .filter((sheet) => sheet.publicId !== item.host && isLed(sheet.publicId))
            .map((sheet) => {
                const request = item.requests.find((candidate) => candidate.team === sheet.publicId);
                return {
                    publicId: sheet.publicId,
                    entitled: sheet.entitled,
                    discriminator: sheet.discriminator,
                    busy: scrims.some((other) => sameTime(other, item) && plays(other, sheet.publicId)),
                    requestPublicId: request?.publicId ?? null,
                    refused: request?.refused ?? false,
                };
            }),
        canWithdraw: isLed(item.opponent),
    };
}

const byDate = (left: MockScrim, right: MockScrim): number => left.begin.getTime() - right.begin.getTime();

export function openMockScrims(): ScrimSummaryDto[] {
    return scrims
        .filter((item) => item.opponent === null)
        .sort(byDate)
        .map(toSummary);
}

export function myMockScrims(): ScrimSummaryDto[] {
    return scrims
        .filter(
            (item) =>
                isLed(item.host) ||
                isLed(item.opponent) ||
                item.requests.some((request) => !request.refused && isLed(request.team)),
        )
        .sort(byDate)
        .map(toSummary);
}

export function mockScrimByPublicId(publicId: string): ScrimDto | null {
    const item = scrims.find((candidate) => candidate.publicId === publicId);
    return item ? toDto(item) : null;
}

export function proposeMockScrim(request: ScrimCreateRequestDto): ScrimDto {
    const created: MockScrim = {
        publicId: crypto.randomUUID(),
        host: request.teamPublicId,
        opponent: null,
        begin: new Date(request.begin),
        end: new Date(request.end),
        format: request.format,
        requests: [],
    };
    scrims = [...scrims, created];
    return toDto(created);
}

export function cancelMockScrim(publicId: string): void {
    scrims = scrims.filter((item) => item.publicId !== publicId);
}

export function withdrawMockScrim(publicId: string): ScrimDto | null {
    scrims = scrims.map((item) => (item.publicId === publicId ? { ...item, opponent: null } : item));
    return mockScrimByPublicId(publicId);
}

export function requestMockScrim(request: ScrimRequestCreateRequestDto): ScrimDto | null {
    const created = { publicId: crypto.randomUUID(), team: request.teamPublicId, refused: false };
    scrims = scrims.map((item) =>
        item.publicId === request.scrimPublicId ? { ...item, requests: [...item.requests, created] } : item,
    );
    return mockScrimByPublicId(request.scrimPublicId);
}

export function takeBackMockRequest(publicId: string): ScrimDto | null {
    const target = scrims.find((item) => item.requests.some((request) => request.publicId === publicId));
    scrims = scrims.map((item) => ({
        ...item,
        requests: item.requests.filter((request) => request.publicId !== publicId),
    }));
    return target ? mockScrimByPublicId(target.publicId) : null;
}

/** Accepting books both teams: they leave the other scrims at that time, as the microservice does. */
export function reviewMockRequest(review: ScrimRequestReviewRequestDto): ScrimDto | null {
    const target = scrims.find((item) => item.requests.some((request) => request.publicId === review.publicId));
    const answered = target?.requests.find((request) => request.publicId === review.publicId);
    if (!target || !answered) {
        return null;
    }
    if (!review.accept) {
        answered.refused = true;
        return toDto(target);
    }
    const teams = [target.host, answered.team];
    target.opponent = answered.team;
    target.requests = [];
    scrims = scrims
        .filter((item) => !(sameTime(item, target) && item.opponent === null && teams.includes(item.host)))
        .map((item) =>
            sameTime(item, target)
                ? { ...item, requests: item.requests.filter((request) => !teams.includes(request.team)) }
                : item,
        );
    return toDto(target);
}
