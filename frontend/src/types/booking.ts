export type BookingStatus =
    | 'Pending'
    | 'Confirmed'
    | 'Cancelled';

export type BookingSort =
    | 'StartAscending'
    | 'StartDescending'
    | 'CreatedAtAscending'
    | 'CreatedAtDescending';

export interface Customer {
    name: string;
    email: string;
}

export interface Booking {
    id: string;
    resourceId: string;
    customer: Customer;
    start: string;
    end: string;
    status: BookingStatus;
    createdAt: string;
    confirmedAt: string | null;
    cancelledAt: string | null;
    cancellationReason: string | null;
}

export interface CreateBookingRequest {
    resourceId: string;
    customer: Customer;
    start: string;
    end: string;
}

export interface CreateBookingResponse {
    id: string;
}

export interface CancelBookingRequest {
    reason?: string;
}

export interface BookingFilters {
    resourceId?: string;
    from?: string;
    to?: string;
    page: number;
    pageSize: number;
    sort: BookingSort;
}

export interface PagedResult<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

export interface ProblemDetails {
    type?: string;
    title?: string;
    status?: number;
    detail?: string;
    instance?: string;
    code?: string;
    correlationId?: string;
    errors?: Record<string, string[]>;
}