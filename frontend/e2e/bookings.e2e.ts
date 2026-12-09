import { randomUUID } from 'node:crypto';
import { expect, test } from '@playwright/test';
import type { Page } from '@playwright/test';

interface BookingInput {
    resourceId: string;
    name: string;
    start: Date;
    end: Date;
}

async function createBooking(
    page: Page,
    booking: BookingInput
): Promise<string> {
    await page.goto('/bookings/new');

    await page.getByLabel('Recurso', {
        exact: true,
    }).fill(booking.resourceId);

    await page.getByLabel('Nombre', {
        exact: true,
    }).fill(booking.name);

    await page.getByLabel('Correo electrónico')
        .fill(`${booking.name.toLowerCase()}@example.com`);

    await page.getByLabel('Fecha de inicio')
        .fill(booking.start.toISOString().slice(0, 16));

    await page.getByLabel('Fecha de fin')
        .fill(booking.end.toISOString().slice(0, 16));

    await page.getByRole('button', {
        name: 'Crear reserva',
        exact: true,
    }).click();

    await expect(page).toHaveURL(
        /\/bookings\/[a-f0-9-]{36}$/
    );

    await expect(page.getByText('Pendiente', {
        exact: true,
    })).toBeVisible();

    return page.url();
}

async function confirmBooking(page: Page) {
    await page.getByRole('button', {
        name: 'Confirmar reserva',
        exact: true,
    }).click();

    await expect(page.getByText('Confirmada', {
        exact: true,
    })).toBeVisible();
}

test('booking lifecycle and overlap protection', async ({ page }) => {
    const resourceId = `E2E-${randomUUID()}`;

    const start = new Date(Date.now() + 24 * 60 * 60_000);

    start.setUTCHours(10, 0, 0, 0);

    const atHour = (hour: number) => {
        const date = new Date(start);

        date.setUTCHours(hour, 0, 0, 0);

        return date;
    };

    let firstBookingUrl = '';
    let overlappingBookingUrl = '';

    await test.step('Create and confirm first booking', async () => {
        firstBookingUrl = await createBooking(page, {
            resourceId,
            name: 'Martin',
            start: atHour(10),
            end: atHour(12),
        });

        await confirmBooking(page);
    });

    await test.step('Reject overlapping booking', async () => {
        overlappingBookingUrl = await createBooking(page, {
            resourceId,
            name: 'Ana',
            start: atHour(11),
            end: atHour(12),
        });

        const responsePromise = page.waitForResponse(
            response =>
                response.url().endsWith('/confirm') &&
                response.request().method() === 'POST'
        );

        await page.getByRole('button', {
            name: 'Confirmar reserva',
            exact: true,
        }).click();

        const response = await responsePromise;

        expect(response.status()).toBe(409);

        const problem = await response.json();

        expect(problem.code).toBe('booking.overlap');

        await expect(page.getByRole('alert')).toContainText(
            'Existe otra reserva confirmada que se solapa con este horario.'
        );

        await expect(page.getByText('Pendiente', {
            exact: true,
        })).toBeVisible();
    });

    await test.step('Allow adjacent booking', async () => {
        await createBooking(page, {
            resourceId,
            name: 'Luis',
            start: atHour(12),
            end: atHour(14),
        });

        await confirmBooking(page);
    });

    await test.step('Cancel first booking', async () => {
        await page.goto(firstBookingUrl);

        await page.getByLabel(
            'Motivo de cancelación (opcional)'
        ).fill('E2E cancellation');

        await page.getByRole('button', {
            name: 'Cancelar reserva',
            exact: true,
        }).click();

        await expect(page.getByText('Cancelada', {
            exact: true,
        })).toBeVisible();

        await expect(page.getByText('E2E cancellation', {
            exact: true,
        })).toBeVisible();
    });

    await test.step('Confirm previously blocked booking', async () => {
        await page.goto(overlappingBookingUrl);

        await confirmBooking(page);
    });
});