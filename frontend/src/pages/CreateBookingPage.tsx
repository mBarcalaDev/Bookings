import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';

import { ApiError } from '../api/httpClient';
import { ErrorMessage } from '../components/ErrorMessage';
import { useCreateBooking } from '../hooks/useBookings';

import {
    toLocalDateTimeInput,
    toUtcIsoString,
} from '../utils/dates';

const bookingSchema = z
    .object({
        resourceId: z.string()
            .trim()
            .min(1, 'Introduce un recurso.'),

        customer: z.object({
            name: z.string()
                .trim()
                .min(1, 'Introduce el nombre del cliente.')
                .max(100, 'El nombre no puede superar los 100 caracteres.'),

            email: z.string()
                .trim()
                .min(1, 'Introduce un correo electrónico.')
                .email('Introduce un correo electrónico válido.'),
        }),

        start: z.string()
            .min(1, 'Introduce la fecha de inicio.')
            .refine(
                (value) => Number.isFinite(Date.parse(value)),
                'La fecha de inicio no es válida.'
            )
            .refine(
                (value) => Date.parse(value) > Date.now(),
                'La fecha de inicio debe ser posterior a la actual.'
            ),

        end: z.string()
            .min(1, 'Introduce la fecha de fin.')
            .refine(
                (value) => Number.isFinite(Date.parse(value)),
                'La fecha de fin no es válida.'
            ),
    })
    .refine(
        (values) => Date.parse(values.end) > Date.parse(values.start),
        {
            path: ['end'],
            message: 'La fecha de fin debe ser posterior al inicio.',
        }
    );

type BookingFormValues = z.infer<typeof bookingSchema>;

const formFields = [
    'resourceId',
    'customer.name',
    'customer.email',
    'start',
    'end',
] as const;

export default function CreateBookingPage() {
    const navigate = useNavigate();
    const { search } = useLocation();

    const mutation = useCreateBooking();

    const [defaultValues] = useState<BookingFormValues>(() => {
        const start = new Date(Date.now() + 60 * 60_000);
        const end = new Date(start.getTime() + 60 * 60_000);

        return {
            resourceId: '',
            customer: {
                name: '',
                email: '',
            },
            start: toLocalDateTimeInput(start),
            end: toLocalDateTimeInput(end),
        };
    });

    const {
        register,
        handleSubmit,
        setError,
        formState: { errors, isSubmitting },
    } = useForm<BookingFormValues>({
        resolver: zodResolver(bookingSchema),
        defaultValues,
    });

    async function onSubmit(values: BookingFormValues) {
        mutation.reset();

        try {
            const result = await mutation.mutateAsync({
                resourceId: values.resourceId,
                customer: values.customer,
                start: toUtcIsoString(values.start),
                end: toUtcIsoString(values.end),
            });

            navigate({
                pathname: `/bookings/${result.id}`,
                search,
            });
        } catch (error) {
            if (error instanceof ApiError) {
                for (const field of formFields) {
                    const messages = error.errors[field];

                    if (messages?.length) {
                        setError(field, {
                            type: 'server',
                            message: messages.join(' '),
                        });
                    }
                }
            }
        }
    }

    const isBusy = isSubmitting || mutation.isPending;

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
                    <h1>Nueva reserva</h1>
                    <p>Introduce los datos para crear una reserva.</p>
                </div>
            </div>

            <form
                className="panel booking-form"
                onSubmit={handleSubmit(onSubmit)}
                noValidate
            >
                {mutation.isError && (
                    <ErrorMessage error={mutation.error} />
                )}

                <h2>Datos de la reserva</h2>

                <label className="form-field">
                    <span>Recurso</span>

                    <input
                        {...register('resourceId')}
                        placeholder="Ej. Room-A"
                        aria-invalid={Boolean(errors.resourceId)}
                    />

                    {errors.resourceId && (
                        <small className="field-error" role="alert">
                            {errors.resourceId.message}
                        </small>
                    )}
                </label>

                <h2>Datos del cliente</h2>

                <div className="form-grid">
                    <label className="form-field">
                        <span>Nombre</span>

                        <input
                            {...register('customer.name')}
                            placeholder="Nombre del cliente"
                            autoComplete="name"
                            aria-invalid={Boolean(errors.customer?.name)}
                        />

                        {errors.customer?.name && (
                            <small className="field-error" role="alert">
                                {errors.customer.name.message}
                            </small>
                        )}
                    </label>

                    <label className="form-field">
                        <span>Correo electrónico</span>

                        <input
                            {...register('customer.email')}
                            type="email"
                            placeholder="cliente@example.com"
                            autoComplete="email"
                            aria-invalid={Boolean(errors.customer?.email)}
                        />

                        {errors.customer?.email && (
                            <small className="field-error" role="alert">
                                {errors.customer.email.message}
                            </small>
                        )}
                    </label>
                </div>

                <h2>Horario</h2>

                <div className="form-grid">
                    <label className="form-field">
                        <span>Fecha de inicio</span>

                        <input
                            {...register('start')}
                            type="datetime-local"
                            aria-invalid={Boolean(errors.start)}
                        />

                        {errors.start && (
                            <small className="field-error" role="alert">
                                {errors.start.message}
                            </small>
                        )}
                    </label>

                    <label className="form-field">
                        <span>Fecha de fin</span>

                        <input
                            {...register('end')}
                            type="datetime-local"
                            aria-invalid={Boolean(errors.end)}
                        />

                        {errors.end && (
                            <small className="field-error" role="alert">
                                {errors.end.message}
                            </small>
                        )}
                    </label>
                </div>

                <p className="muted">
                    Las fechas se muestran en tu zona horaria local.
                    La reserva se creará en estado pendiente.
                </p>

                <div className="form-actions">
                    <Link
                        to={{ pathname: '/bookings', search }}
                        className="button button-secondary"
                    >
                        Volver
                    </Link>

                    <button
                        type="submit"
                        className="button button-primary"
                        disabled={isBusy}
                    >
                        {isBusy ? 'Creando...' : 'Crear reserva'}
                    </button>
                </div>
            </form>
        </section>
    );
}