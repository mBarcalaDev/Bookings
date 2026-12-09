import { ApiError } from '../api/httpClient';

interface ErrorMessageProps {
    error: unknown;
    onRetry?: () => void;
}

const errorMessages: Record<string, string> = {
    'booking.overlap':
        'Existe otra reserva confirmada que se solapa con este horario.',

    'booking.invalid_transition':
        'No se puede realizar esta operación en el estado actual.',

    'booking.not_found':
        'No se ha encontrado la reserva.',

    'booking.concurrent_update':
        'La reserva ha sido modificada. Actualiza los datos e inténtalo de nuevo.',

    'booking.start_in_past':
        'La fecha de inicio debe ser posterior a la actual.',

    'validation.failed':
        'Revisa los datos introducidos.',

    'request.invalid':
        'La petición contiene datos no válidos.',

    'server.internal_error':
        'Se ha producido un error inesperado en el servidor.',
};

export function ErrorMessage({
                                 error,
                                 onRetry,
                             }: ErrorMessageProps) {
    const message =
        error instanceof ApiError
            ? errorMessages[error.code ?? ''] ?? error.message
            : error instanceof TypeError
                ? 'No se ha podido conectar con el servidor.'
                : 'Se ha producido un error inesperado.';

    return (
        <div className="error-message" role="alert">
            <strong>No se ha podido completar la operación</strong>

            <p>{message}</p>

            {error instanceof ApiError &&
                error.problem.correlationId && (
                    <small>
                        Referencia: {error.problem.correlationId}
                    </small>
                )}

            {onRetry && (
                <button
                    type="button"
                    className="button button-secondary"
                    onClick={onRetry}
                >
                    Reintentar
                </button>
            )}
        </div>
    );
}