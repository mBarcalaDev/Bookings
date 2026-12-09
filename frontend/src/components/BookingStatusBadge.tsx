import type { BookingStatus } from '../types/booking';

interface BookingStatusBadgeProps {
    status: BookingStatus;
}

const statusLabels: Record<BookingStatus, string> = {
    Pending: 'Pendiente',
    Confirmed: 'Confirmada',
    Cancelled: 'Cancelada',
};

export function BookingStatusBadge({
                                       status,
                                   }: BookingStatusBadgeProps) {
    return (
        <span
            className={`status-badge status-${status.toLowerCase()}`}
        >
      {statusLabels[status]}
    </span>
    );
}