import { useRef, useState } from 'react';
import type { FormEvent } from 'react';

import {
    Link,
    useNavigate,
    useSearchParams,
} from 'react-router-dom';

import { GenericTable } from '../components/GenericTable';
import type { TableColumn } from '../components/GenericTable';
import { BookingStatusBadge } from '../components/BookingStatusBadge';
import { ErrorMessage } from '../components/ErrorMessage';

import { useBookings } from '../hooks/useBookings';

import type {
    Booking,
    BookingFilters,
    BookingSort,
} from '../types/booking';

import {
    formatDateTime,
    toLocalDateTimeInput,
    toUtcIsoString,
} from '../utils/dates';

const sortOptions: {
    value: BookingSort;
    label: string;
}[] = [
    {
        value: 'StartAscending',
        label: 'Inicio ascendente',
    },
    {
        value: 'StartDescending',
        label: 'Inicio descendente',
    },
    {
        value: 'CreatedAtAscending',
        label: 'Creación ascendente',
    },
    {
        value: 'CreatedAtDescending',
        label: 'Creación descendente',
    },
];

const pageSizes = [10, 20, 50, 100];

const columns: TableColumn<Booking>[] = [
    {
        key: 'resource',
        header: 'Recurso',
        render: (booking) => booking.resourceId,
    },
    {
        key: 'customer',
        header: 'Cliente',
        render: (booking) => booking.customer.name,
    },
    {
        key: 'start',
        header: 'Inicio',
        render: (booking) => formatDateTime(booking.start),
    },
    {
        key: 'end',
        header: 'Fin',
        render: (booking) => formatDateTime(booking.end),
    },
    {
        key: 'status',
        header: 'Estado',
        render: (booking) => (
            <BookingStatusBadge status={booking.status} />
        ),
    },
];

function readPositiveInteger(
    value: string | null,
    fallback: number
): number {
    const parsed = Number(value);

    return Number.isSafeInteger(parsed) &&
    parsed > 0 &&
    parsed <= 2_147_483_647
        ? parsed
        : fallback;
}

function readFilters(
    params: URLSearchParams
): BookingFilters {
    const sort = sortOptions.find(
        (option) => option.value === params.get('sort')
    );

    const pageSize = readPositiveInteger(
        params.get('pageSize'),
        10
    );

    return {
        resourceId: params.get('resourceId') || undefined,
        from: params.get('from') || undefined,
        to: params.get('to') || undefined,
        page: readPositiveInteger(params.get('page'), 1),
        pageSize: pageSizes.includes(pageSize)
            ? pageSize
            : 10,
        sort: sort?.value ?? 'StartAscending',
    };
}

function toInputDate(value?: string): string {
    if (!value) {
        return '';
    }

    const date = new Date(value);

    return Number.isNaN(date.getTime())
        ? ''
        : toLocalDateTimeInput(date);
}

export default function BookingsListPage() {
    const navigate = useNavigate();

    const [searchParams, setSearchParams] = useSearchParams();

    const formRef = useRef<HTMLFormElement>(null);

    const [filterError, setFilterError] =
        useState<string | null>(null);

    const filters = readFilters(searchParams);

    const listSearch = searchParams.toString();

    const returnSearch = listSearch
        ? `?${listSearch}`
        : '';

    const query = useBookings(filters);

    function handleFilterSubmit(
        event: FormEvent<HTMLFormElement>
    ) {
        event.preventDefault();

        const formData = new FormData(event.currentTarget);

        const resourceId = String(
            formData.get('resourceId') ?? ''
        ).trim();

        const from = String(formData.get('from') ?? '');
        const to = String(formData.get('to') ?? '');

        if (from && to && Date.parse(from) >= Date.parse(to)) {
            setFilterError(
                'La fecha Hasta debe ser posterior a la fecha Desde.'
            );
            return;
        }

        setFilterError(null);

        const params = new URLSearchParams();

        if (resourceId) {
            params.set('resourceId', resourceId);
        }

        if (from) {
            params.set('from', toUtcIsoString(from));
        }

        if (to) {
            params.set('to', toUtcIsoString(to));
        }

        params.set(
            'sort',
            String(formData.get('sort') ?? 'StartAscending')
        );

        params.set(
            'pageSize',
            String(formData.get('pageSize') ?? '10')
        );

        params.set('page', '1');

        setSearchParams(params);
    }

    function handleClearFilters() {
        formRef.current?.reset();
        setFilterError(null);
        setSearchParams(new URLSearchParams());
    }

    function changePage(page: number) {
        const params = new URLSearchParams(searchParams);

        params.set('page', String(page));

        setSearchParams(params);
    }

    const totalCount = query.data?.totalCount ?? 0;

    const totalPages = Math.max(
        1,
        Math.ceil(totalCount / filters.pageSize)
    );

    return (
        <section>
            <div className="page-header">
                <div>
                    <h1>Reservas</h1>
                    <p>
                        Consulta y gestiona las reservas de tus recursos.
                    </p>
                </div>

                <Link
                    to={{
                        pathname: '/bookings/new',
                        search: returnSearch,
                    }}
                    className="button button-primary"
                >
                    + Nueva reserva
                </Link>
            </div>

            <form
                ref={formRef}
                key={searchParams.toString()}
                className="panel filters"
                onSubmit={handleFilterSubmit}
                onChange={() => setFilterError(null)}
            >
                <label className="form-field">
                    <span>Recurso</span>

                    <input
                        name="resourceId"
                        placeholder="Todos los recursos"
                        defaultValue={filters.resourceId ?? ''}
                    />
                </label>

                <label className="form-field">
                    <span>Desde</span>

                    <input
                        name="from"
                        type="datetime-local"
                        defaultValue={toInputDate(filters.from)}
                    />
                </label>

                <label className="form-field">
                    <span>Hasta</span>

                    <input
                        name="to"
                        type="datetime-local"
                        defaultValue={toInputDate(filters.to)}
                    />
                </label>

                <label className="form-field">
                    <span>Ordenación</span>

                    <select
                        name="sort"
                        defaultValue={filters.sort}
                    >
                        {sortOptions.map((option) => (
                            <option
                                key={option.value}
                                value={option.value}
                            >
                                {option.label}
                            </option>
                        ))}
                    </select>
                </label>

                <label className="form-field">
                    <span>Resultados por página</span>

                    <select
                        name="pageSize"
                        defaultValue={filters.pageSize}
                    >
                        {pageSizes.map((size) => (
                            <option key={size} value={size}>
                                {size}
                            </option>
                        ))}
                    </select>
                </label>

                <div className="filter-actions">
                    <button
                        type="submit"
                        className="button button-primary"
                    >
                        Filtrar
                    </button>

                    <button
                        type="button"
                        className="button button-secondary"
                        onClick={handleClearFilters}
                    >
                        Limpiar
                    </button>
                </div>
            </form>

            {filterError && (
                <p className="field-error" role="alert">
                    {filterError}
                </p>
            )}

            {query.isPending && (
                <div
                    className="panel loading-state"
                    role="status"
                >
                    Cargando reservas...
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
                    <GenericTable
                        columns={columns}
                        rows={query.data.items}
                        getRowKey={(booking) => booking.id}
                        onRowClick={(booking) =>
                            navigate({
                                pathname: `/bookings/${booking.id}`,
                                search: returnSearch,
                            })
                        }
                        emptyMessage="No se han encontrado reservas."
                    />

                    <div className="pagination">
                        <span>
                            {totalCount} reservas · Página{' '}
                            {filters.page} de {totalPages}
                        </span>

                        <div className="pagination-actions">
                            <button
                                type="button"
                                className="button button-secondary"
                                disabled={filters.page <= 1}
                                onClick={() =>
                                    changePage(filters.page - 1)
                                }
                            >
                                Anterior
                            </button>

                            <button
                                type="button"
                                className="button button-secondary"
                                disabled={filters.page >= totalPages}
                                onClick={() =>
                                    changePage(filters.page + 1)
                                }
                            >
                                Siguiente
                            </button>
                        </div>
                    </div>
                </>
            )}
        </section>
    );
}