import { useState } from 'react';
import type { FormEvent } from 'react';

import {
    Link,
    useLocation,
    useParams,
} from 'react-router-dom';

import { BookingStatusBadge } from '../components/BookingStatusBadge';
import { ErrorMessage } from '../components/ErrorMessage';

import {
    useBooking,
    useConfirmBooking,
    useCancelBooking,
} from '../hooks/useBookings';

import { formatDateTime } from '../utils/dates';

export default function BookingDetailPage() {
    const { id = '' } = useParams<{ id: string }>();
    const { search } = useLocation();

    const query = useBooking(id);

    const confirmMutation = useConfirmBooking(id);
    const cancelMutation = useCancelBooking(id);

    const [reason, setReason] = useState('');

    const isBusy =
        confirmMutation.isPending ||
        cancelMutation.isPending;

    function handleConfirm() {
        cancelMutation.reset();
        confirmMutation.mutate();
    }

    function handleCancel(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();

        confirmMutation.reset();

        cancelMutation.mutate({
            reason: reason.trim() || undefined,
        });
    }

    const actionError =
        confirmMutation.error ?? cancelMutation.error;

    return (
        <section>
            <Link
                to={{ pathname: '/bookings', search }}
                className="back-link"
            >
                ← Volver a reservas
            </Link>

            <div className="page-header">
                <div>
                    <h1>Detalle de reserva</h1>
                    <p>Consulta la información y gestiona su estado.</p>
                </div>

                <button
                    type="button"
                    className="button button-secondary"
                    disabled={query.isFetching || isBusy}
                    onClick={() => {
                        void query.refetch();
                    }}
                >
                    Actualizar
                </button>
            </div>

            {query.isPending && (
                <div className="panel loading-state" role="status">
                    Cargando reserva...
                </div>
            )}

            {query.isError && (
                <ErrorMessage
                    error={query.error}
                    onRetry={() => {
                        void query.refetch();
                    }}
                />
            )}

            {query.data && !query.isError && (
                <>
                    <div className="panel booking-detail">
                        <div className="detail-header">
                            <div>
                                <span className="muted">Recurso</span>
                                <h2>{query.data.resourceId}</h2>
                            </div>

                            <BookingStatusBadge status={query.data.status} />
                        </div>

                        <dl className="detail-grid">
                            <div>
                                <dt>Identificador</dt>
                                <dd>{query.data.id}</dd>
                            </div>

                            <div>
                                <dt>Cliente</dt>
                                <dd>{query.data.customer.name}</dd>
                            </div>

                            <div>
                                <dt>Correo electrónico</dt>
                                <dd>{query.data.customer.email}</dd>
                            </div>

                            <div>
                                <dt>Inicio</dt>
                                <dd>{formatDateTime(query.data.start)}</dd>
                            </div>

                            <div>
                                <dt>Fin</dt>
                                <dd>{formatDateTime(query.data.end)}</dd>
                            </div>

                            <div>
                                <dt>Fecha de creación</dt>
                                <dd>{formatDateTime(query.data.createdAt)}</dd>
                            </div>

                            <div>
                                <dt>Fecha de confirmación</dt>
                                <dd>{formatDateTime(query.data.confirmedAt)}</dd>
                            </div>

                            <div>
                                <dt>Fecha de cancelación</dt>
                                <dd>{formatDateTime(query.data.cancelledAt)}</dd>
                            </div>

                            <div>
                                <dt>Motivo de cancelación</dt>
                                <dd>{query.data.cancellationReason || '—'}</dd>
                            </div>
                        </dl>
                    </div>

                    {actionError && (
                        <ErrorMessage error={actionError} />
                    )}

                    {query.data.status === 'Pending' && (
                        <div className="panel">
                            <h2>Confirmar reserva</h2>

                            <p className="muted">
                                La reserva se confirmará si no existe otra
                                reserva confirmada que se solape con su horario.
                            </p>

                            <button
                                type="button"
                                className="button button-primary"
                                disabled={isBusy}
                                onClick={handleConfirm}
                            >
                                {confirmMutation.isPending
                                    ? 'Confirmando...'
                                    : 'Confirmar reserva'}
                            </button>
                        </div>
                    )}

                    {query.data.status !== 'Cancelled' && (
                        <form
                            className="panel cancellation-form"
                            onSubmit={handleCancel}
                        >
                            <h2>Cancelar reserva</h2>

                            <label className="form-field">
                                <span>Motivo de cancelación (opcional)</span>

                                <textarea
                                    value={reason}
                                    onChange={(event) => {
                                        setReason(event.target.value);
                                    }}
                                    placeholder="Introduce un motivo..."
                                    rows={3}
                                    disabled={isBusy}
                                />
                            </label>

                            <div className="form-actions">
                                <button
                                    type="submit"
                                    className="button button-danger"
                                    disabled={isBusy}
                                >
                                    {cancelMutation.isPending
                                        ? 'Cancelando...'
                                        : 'Cancelar reserva'}
                                </button>
                            </div>
                        </form>
                    )}

                    {query.data.status === 'Cancelled' && (
                        <div className="panel muted">
                            Esta reserva está cancelada y no admite
                            más cambios de estado.
                        </div>
                    )}
                </>
            )}
        </section>
    );
}