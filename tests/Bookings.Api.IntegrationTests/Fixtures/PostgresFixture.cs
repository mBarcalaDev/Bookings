using Bookings.Application;
using Bookings.Infrastructure;
using Bookings.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Bookings.Api.IntegrationTests.Fixtures;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder()
            .WithImage("postgres:16")
            .Build();

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateContext();

        await context.Database.MigrateAsync();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(
            _container.GetConnectionString());

        _services = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });
    }

    public AsyncServiceScope CreateScope()
    {
        return _services.CreateAsyncScope();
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
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}