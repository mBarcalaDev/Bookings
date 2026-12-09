import { httpClient } from './httpClient';

import type {
    Booking,
    BookingFilters,
    CancelBookingRequest,
    CreateBookingRequest,
    CreateBookingResponse,
    PagedResult,
} from '../types/booking';

export const bookingsApi = {
    getAll(
        filters: BookingFilters,
        signal?: AbortSignal
    ): Promise<PagedResult<Booking>> {
        const params = new URLSearchParams();

        if (filters.resourceId) {
            params.set('resourceId', filters.resourceId);
        }

        if (filters.from) {
            params.set('from', filters.from);
        }

        if (filters.to) {
            params.set('to', filters.to);
        }

        params.set('page', String(filters.page));
        params.set('pageSize', String(filters.pageSize));
        params.set('sort', filters.sort);

        return httpClient<PagedResult<Booking>>(
            `/bookings?${params.toString()}`,
            { signal }
        );
    },

    getById(
        id: string,
        signal?: AbortSignal
    ): Promise<Booking> {
        return httpClient<Booking>(`/bookings/${id}`, {
            signal,
        });
    },

    create(
        request: CreateBookingRequest
    ): Promise<CreateBookingResponse> {
        return httpClient<CreateBookingResponse>(
            '/bookings',
            {
                method: 'POST',
                body: JSON.stringify(request),
            }
        );
    },

    confirm(id: string): Promise<void> {
        return httpClient<void>(
            `/bookings/${id}/confirm`,
            {
                method: 'POST',
            }
        );
    },

    cancel(
        id: string,
        request: CancelBookingRequest
    ): Promise<void> {
        return httpClient<void>(
            `/bookings/${id}/cancel`,
            {
                method: 'POST',
                body: JSON.stringify(request),
            }
        );
    },
};