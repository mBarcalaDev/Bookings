import type { Key, ReactNode } from 'react';

export interface TableColumn<T> {
    key: string;
    header: string;
    render: (row: T) => ReactNode;
}

interface GenericTableProps<T> {
    columns: readonly TableColumn<T>[];
    rows: readonly T[];
    getRowKey: (row: T) => Key;
    onRowClick?: (row: T) => void;
    emptyMessage?: string;
}

export function GenericTable<T>({
                                    columns,
                                    rows,
                                    getRowKey,
                                    onRowClick,
                                    emptyMessage = 'No hay resultados.',
                                }: GenericTableProps<T>) {
    return (
        <div className="table-container">
            <table className="generic-table">
                <thead>
                <tr>
                    {columns.map((column) => (
                        <th key={column.key} scope="col">
                            {column.header}
                        </th>
                    ))}
                </tr>
                </thead>

                <tbody>
                {rows.length === 0 ? (
                    <tr>
                        <td
                            colSpan={columns.length}
                            className="empty-state"
                        >
                            {emptyMessage}
                        </td>
                    </tr>
                ) : (
                    rows.map((row) => (
                        <tr
                            key={getRowKey(row)}
                            className={
                                onRowClick ? 'clickable-row' : undefined
                            }
                            tabIndex={onRowClick ? 0 : undefined}
                            onClick={
                                onRowClick
                                    ? () => onRowClick(row)
                                    : undefined
                            }
                            onKeyDown={(event) => {
                                if (
                                    onRowClick &&
                                    event.key === 'Enter' &&
                                    event.target === event.currentTarget
                                ) {
                                    event.preventDefault();
                                    onRowClick(row);
                                }
                            }}
                        >
                            {columns.map((column) => (
                                <td key={column.key}>
                                    {column.render(row)}
                                </td>
                            ))}
                        </tr>
                    ))
                )}
                </tbody>
            </table>
        </div>
    );
}