using Bookings.Api.IntegrationTests.Fixtures;
using Bookings.Application.Bookings.Queries;
using Bookings.Application.Common.Interfaces;
using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.Specifications;
using Bookings.Domain.Bookings.ValueObjects;
using Bookings.Domain.Common;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bookings.Api.IntegrationTests.Persistence;

public class BookingPersistenceTests
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    private static readonly DateTimeOffset Now =
        new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly TimeProvider Clock =
        new FixedTimeProvider();

    public BookingPersistenceTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Repository_ShouldPersistAndRetrieveBooking()
    {
        var booking = CreateBooking(
            NewResourceId(), 10, 11);

        await using (var scope = _fixture.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<BookingsDbContext>();

            var repository = new BookingRepository(context);

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            await repository.AddAsync(booking);
            await unitOfWork.SaveChangesAsync();
        }

        await using var readContext = _fixture.CreateContext();

        var readRepository = new BookingRepository(readContext);

        var result = await readRepository.GetByIdAsync(booking.Id);

        Assert.NotNull(result);
        Assert.Equal(booking.Id, result.Id);
        Assert.Equal(booking.ResourceId, result.ResourceId);
        Assert.Equal(booking.Customer, result.Customer);
        Assert.Equal(booking.Range, result.Range);
        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Empty(result.DomainEvents);
    }

    [Fact]
    public async Task Specification_ShouldFindOverlappingBookings()
    {
        var resourceId = NewResourceId();

        var booking = CreateBooking(resourceId, 10, 11);
        booking.Confirm(false, Clock);

        await using var scope = _fixture.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var repository = new BookingRepository(context);

        var unitOfWork = scope.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        await repository.AddAsync(booking);
        await unitOfWork.SaveChangesAsync();

        var overlapping = new ConfirmedOverlappingBookingSpec(
            booking.ResourceId,
            new DateRange(
                Now.AddHours(10.5),
                Now.AddHours(11.5)),
            BookingId.New());

        var adjacent = new ConfirmedOverlappingBookingSpec(
            booking.ResourceId,
            new DateRange(
                Now.AddHours(11),
                Now.AddHours(12)),
            BookingId.New());

        Assert.True(await repository.AnyAsync(overlapping));
        Assert.False(await repository.AnyAsync(adjacent));
    }

    [Fact]
    public async Task ReadRepository_ShouldFilterSortAndPaginate()
    {
        var resourceId = NewResourceId();

        var first = CreateBooking(resourceId, 9, 11);
        var second = CreateBooking(resourceId, 11, 13);
        var adjacent = CreateBooking(resourceId, 12, 14);
        var otherResource = CreateBooking(
            NewResourceId(), 10, 11);

        await using var context = _fixture.CreateContext();

        context.Bookings.AddRange(
            first,
            second,
            adjacent,
            otherResource);

        await context.SaveChangesAsync();

        var repository = new BookingReadRepository(context);

        var criteria = new BookingSearchCriteria(
            resourceId,
            Now.AddHours(10),
            Now.AddHours(12),
            1,
            1,
            BookingSort.StartDescending);

        var firstPage = await repository.GetAsync(criteria);

        var secondPage = await repository.GetAsync(
            criteria with { Page = 2 });

        Assert.Equal(2, firstPage.TotalCount);
        Assert.Equal(2, secondPage.TotalCount);

        Assert.Equal(
            second.Id.Value,
            Assert.Single(firstPage.Items).Id);

        Assert.Equal(
            first.Id.Value,
            Assert.Single(secondPage.Items).Id);
    }

    [Fact]
    public async Task ConcurrentConfirmations_ShouldPreventOverlap()
    {
        var resourceId = NewResourceId();

        var first = CreateBooking(resourceId, 10, 11);
        var second = CreateBooking(resourceId, 10.5, 11.5);

        await using (var setupContext = _fixture.CreateContext())
        {
            setupContext.Bookings.AddRange(first, second);

            await setupContext.SaveChangesAsync();
        }

        await using var scopeA = _fixture.CreateScope();
        await using var scopeB = _fixture.CreateScope();

        var contextA = scopeA.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var contextB = scopeB.ServiceProvider
            .GetRequiredService<BookingsDbContext>();

        var repositoryA = new BookingRepository(contextA);
        var repositoryB = new BookingRepository(contextB);

        var bookingA = (await repositoryA.GetByIdAsync(first.Id))!;
        var bookingB = (await repositoryB.GetByIdAsync(second.Id))!;

        var specA = new ConfirmedOverlappingBookingSpec(
            bookingA.ResourceId,
            bookingA.Range,
            bookingA.Id);

        var specB = new ConfirmedOverlappingBookingSpec(
            bookingB.ResourceId,
            bookingB.Range,
            bookingB.Id);

        var overlapA = await repositoryA.AnyAsync(specA);
        var overlapB = await repositoryB.AnyAsync(specB);

        Assert.False(overlapA);
        Assert.False(overlapB);

        bookingA.Confirm(overlapA, Clock);
        bookingB.Confirm(overlapB, Clock);

        var unitOfWorkA = scopeA.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var unitOfWorkB = scopeB.ServiceProvider
            .GetRequiredService<IUnitOfWork>();

        var results = await Task.WhenAll(
            Record.ExceptionAsync(() =>
                unitOfWorkA.SaveChangesAsync()),
            Record.ExceptionAsync(() =>
                unitOfWorkB.SaveChangesAsync()));

        Assert.Single(results.Where(x => x is null));

        var exception = Assert.IsType<DomainException>(
            Assert.Single(results.OfType<Exception>()));

        Assert.Contains(
            exception.Code,
            new[] { "booking.overlap", "booking.concurrent_update" });

        await using var verificationContext =
            _fixture.CreateContext();

        var resource = new ResourceId(resourceId);

        var bookings = await verificationContext.Bookings
            .AsNoTracking()
            .Where(x => x.ResourceId == resource)
            .ToListAsync();

        Assert.Equal(2, bookings.Count);

        Assert.Single(bookings.Where(
            x => x.Status == BookingStatus.Confirmed));

        Assert.Single(bookings.Where(
            x => x.Status == BookingStatus.Pending));
    }

    private static string NewResourceId()
    {
        return $"Room-{Guid.NewGuid():N}";
    }

    private static Booking CreateBooking(
        string resourceId,
        double start,
        double end)
    {
        return Booking.Create(
            new ResourceId(resourceId),
            new Customer(
                "Test Customer",
                new Email("test@example.com")),
            new DateRange(
                Now.AddHours(start),
                Now.AddHours(end)),
            Clock);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}