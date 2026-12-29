export interface Environment {
    production: boolean;
    apiUrl: string;
    useMocks?: boolean;
    /** Where this front serves its own files, seen from the shell. */
    assetsUrl: string;
    assetsBaseUrl: string;
    hubUrl?: string;
}
