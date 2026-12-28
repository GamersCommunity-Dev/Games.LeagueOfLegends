export interface ScrimPeriod {
    begin: Date;
    end: Date;
}

/** An end that is not after the beginning is on the next day. Null while a field is empty. */
export function scrimPeriod(date: string, beginTime: string, endTime: string): ScrimPeriod | null {
    const begin = new Date(`${date}T${beginTime}`);
    const end = new Date(`${date}T${endTime}`);
    if (isNaN(begin.getTime()) || isNaN(end.getTime())) {
        return null;
    }
    if (end <= begin) {
        end.setDate(end.getDate() + 1);
    }
    return { begin, end };
}
