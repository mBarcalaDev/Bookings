import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { GenericTable } from './GenericTable';
import type { TableColumn } from './GenericTable';

interface TestCustomer {
    id: number;
    name: string;
    email: string;
}

const customers: TestCustomer[] = [
    {
        id: 1,
        name: 'Martin',
        email: 'martin@example.com',
    },
    {
        id: 2,
        name: 'Ana',
        email: 'ana@example.com',
    },
];

const columns: TableColumn<TestCustomer>[] = [
    {
        key: 'name',
        header: 'Nombre',
        render: (customer) => customer.name,
    },
    {
        key: 'email',
        header: 'Correo',
        render: (customer) => customer.email,
    },
];

describe('GenericTable', () => {
    it('renders column headers and rows', () => {
        render(
            <GenericTable
                columns={columns}
                rows={customers}
                getRowKey={(customer) => customer.id}
            />
        );

        expect(
            screen.getByRole('columnheader', {
                name: 'Nombre',
            })
        ).toBeInTheDocument();

        expect(
            screen.getByRole('columnheader', {
                name: 'Correo',
            })
        ).toBeInTheDocument();

        expect(screen.getByText('Martin'))
            .toBeInTheDocument();

        expect(screen.getByText('ana@example.com'))
            .toBeInTheDocument();

        expect(screen.getAllByRole('row')).toHaveLength(3);
    });

    it('renders an empty state when there are no rows', () => {
        render(
            <GenericTable
                columns={columns}
                rows={[]}
                getRowKey={(customer) => customer.id}
                emptyMessage="No hay clientes."
            />
        );

        expect(screen.getByText('No hay clientes.'))
            .toBeInTheDocument();
    });

    it('calls onRowClick when a row is clicked', async () => {
        const user = userEvent.setup();
        const onRowClick = vi.fn();

        render(
            <GenericTable
                columns={columns}
                rows={customers}
                getRowKey={(customer) => customer.id}
                onRowClick={onRowClick}
            />
        );

        await user.click(screen.getByText('Martin'));

        expect(onRowClick).toHaveBeenCalledTimes(1);

        expect(onRowClick)
            .toHaveBeenCalledWith(customers[0]);
    });

    it('calls onRowClick when Enter is pressed', async () => {
        const user = userEvent.setup();
        const onRowClick = vi.fn();

        render(
            <GenericTable
                columns={columns}
                rows={customers}
                getRowKey={(customer) => customer.id}
                onRowClick={onRowClick}
            />
        );

        await user.tab();

        const row = screen.getByRole('row', {
            name: /Martin/,
        });

        expect(row).toHaveFocus();

        await user.keyboard('{Enter}');

        expect(onRowClick).toHaveBeenCalledTimes(1);

        expect(onRowClick)
            .toHaveBeenCalledWith(customers[0]);
    });
});