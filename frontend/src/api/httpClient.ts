import type { ProblemDetails } from '../types/booking';

const API_URL = (
    import.meta.env.VITE_API_URL ??
    'http://localhost:5128/api'
).replace(/\/+$/, '');

export class ApiError extends Error {
    readonly status: number;
    readonly problem: ProblemDetails;

    constructor(status: number, problem: ProblemDetails) {
        super(
            problem.detail ??
            problem.title ??
            'An unexpected error occurred.'
        );

        this.name = 'ApiError';
        this.status = status;
        this.problem = problem;
    }

    get code(): string | undefined {
        return this.problem.code;
    }

    get errors(): Record<string, string[]> {
        return this.problem.errors ?? {};
    }
}

export async function httpClient<T>(
    path: string,
    options: RequestInit = {}
): Promise<T> {
    const headers = new Headers(options.headers);

    headers.set(
        'Accept',
        'application/json, application/problem+json'
    );

    if (options.body && !headers.has('Content-Type')) {
        headers.set('Content-Type', 'application/json');
    }

    const correlationId =
        headers.get('X-Correlation-Id') ??
        crypto.randomUUID();

    headers.set('X-Correlation-Id', correlationId);

    const response = await fetch(`${API_URL}${path}`, {
        ...options,
        headers,
    });

    if (!response.ok) {
        const problem: ProblemDetails = await response
            .json()
            .catch(() => ({
                title: response.statusText,
                status: response.status,
            }));

        problem.correlationId ??=
            response.headers.get('X-Correlation-Id') ??
            correlationId;

        throw new ApiError(response.status, problem);
    }

    const body = await response.text();

    return body
        ? (JSON.parse(body) as T)
        : (undefined as T);
}