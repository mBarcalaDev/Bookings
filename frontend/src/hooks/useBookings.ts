import {
    useMutation,
    useQuery,
    useQueryClient,
} from '@tanstack/react-query';

import { bookingsApi } from '../api/bookingsApi';

import type {
    BookingFilters,
    CancelBookingRequest,
} from '../types/booking';

export const bookingKeys = {
    all: ['bookings'] as const,

    lists: () =>
        [...bookingKeys.all, 'list'] as const,

    list: (filters: BookingFilters) =>
        [...bookingKeys.lists(), filters] as const,

    details: () =>
        [...bookingKeys.all, 'detail'] as const,

    detail: (id: string) =>
        [...bookingKeys.details(), id] as const,
};

export function useBookings(filters: BookingFilters) {
    return useQuery({
        queryKey: bookingKeys.list(filters),
        queryFn: ({ signal }) =>
            bookingsApi.getAll(filters, signal),
    });
}

export function useBooking(id: string) {
    return useQuery({
        queryKey: bookingKeys.detail(id),
        queryFn: ({ signal }) =>
            bookingsApi.getById(id, signal),
        enabled: Boolean(id),
    });
}

export function useCreateBooking() {
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: bookingsApi.create,

        onSuccess: async () => {
            await queryClient.invalidateQueries({
                queryKey: bookingKeys.lists(),
            });
        },
    });
}

export function useConfirmBooking(id: string) {
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: () => bookingsApi.confirm(id),

        onSuccess: async () => {
            await queryClient.invalidateQueries({
                queryKey: bookingKeys.all,
            });
        },
    });
}

export function useCancelBooking(id: string) {
    const queryClient = useQueryClient();

    return useMutation({
        mutationFn: (request: CancelBookingRequest) =>
            bookingsApi.cancel(id, request),

        onSuccess: async () => {
            await queryClient.invalidateQueries({
                queryKey: bookingKeys.all,
            });
        },
    });
}