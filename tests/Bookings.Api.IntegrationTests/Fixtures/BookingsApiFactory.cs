using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Bookings.Api.IntegrationTests.Fixtures;

public sealed class BookingsApiFactory
    : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string _rabbitHost;
    private readonly int _rabbitPort;

    public BookingsApiFactory(
        string connectionString,
        string rabbitHost,
        int rabbitPort)
    {
        _connectionString = connectionString;
        _rabbitHost = rabbitHost;
        _rabbitPort = rabbitPort;
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Bookings"] =
                        _connectionString,

                    ["RabbitMq:Host"] =
                        _rabbitHost,

                    ["RabbitMq:Port"] =
                        _rabbitPort.ToString(),

                    ["RabbitMq:Username"] = "bookings",

                    ["RabbitMq:Password"] = "bookings"
                });
        });

        return base.CreateHost(builder);
    }
}