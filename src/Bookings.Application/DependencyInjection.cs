using Bookings.Application.Common.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Bookings.Application.Common.Models;

namespace Bookings.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.TryAddSingleton<TimeProvider>(
            TimeProvider.System);

        services.AddValidatorsFromAssembly(assembly);

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);

            configuration.AddOpenBehavior(
                typeof(LoggingBehavior<,>));

            configuration.AddOpenBehavior(
                typeof(ValidationBehavior<,>));
        });
        
        services.AddScoped<CorrelationContext>();
        return services;
    }
}