const dateFormatter = new Intl.DateTimeFormat('es-ES', {
    dateStyle: 'short',
    timeStyle: 'short',
});

export function formatDateTime(
    value: string | null | undefined
): string {
    if (!value) {
        return '—';
    }

    return dateFormatter.format(new Date(value));
}

export function toUtcIsoString(value: string): string {
    return new Date(value).toISOString();
}

export function toLocalDateTimeInput(value: Date): string {
    const localDate = new Date(
        value.getTime() -
        value.getTimezoneOffset() * 60_000
    );

    return localDate.toISOString().slice(0, 16);
}