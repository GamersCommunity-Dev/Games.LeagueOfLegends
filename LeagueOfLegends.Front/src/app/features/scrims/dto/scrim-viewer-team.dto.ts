export interface ScrimViewerTeamDto {
    publicId: string;
    entitled: string;
    discriminator: string;
    busy: boolean;
    requestPublicId?: string | null;
    refused: boolean;
}
