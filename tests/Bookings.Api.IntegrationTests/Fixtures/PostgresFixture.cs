using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace Bookings.Api.IntegrationTests.Fixtures;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder()
            .WithImage("postgres:16")
            .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }

    public BookingsDbContext CreateContext()
    {
        var options =
            new DbContextOptionsBuilder<BookingsDbContext>()
                .UseNpgsql(_container.GetConnectionString())
                .Options;

        return new BookingsDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}