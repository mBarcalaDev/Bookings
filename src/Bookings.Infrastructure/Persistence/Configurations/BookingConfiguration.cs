using Bookings.Domain.Bookings;
using Bookings.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration
    : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("bookings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(
                id => id.Value,
                value => new BookingId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.ResourceId)
            .HasConversion(
                id => id.Value,
                value => new ResourceId(value))
            .HasColumnName("resource_id")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .HasColumnName("status")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.ConfirmedAt)
            .HasColumnName("confirmed_at");

        builder.Property(x => x.CancelledAt)
            .HasColumnName("cancelled_at");

        builder.Property(x => x.CancellationReason)
            .HasColumnName("cancellation_reason");

        builder.OwnsOne(x => x.Customer, customer =>
        {
            customer.Property(x => x.Name)
                .HasColumnName("customer_name")
                .HasMaxLength(100)
                .IsRequired();

            customer.Property(x => x.Email)
                .HasConversion(
                    email => email.Value,
                    value => new Email(value))
                .HasColumnName("customer_email")
                .IsRequired();

            customer.Property<uint>("Version")
                .HasColumnName("xmin")
                .IsRowVersion();
        });

        builder.Navigation(x => x.Customer)
            .IsRequired();

        builder.OwnsOne(x => x.Range, range =>
        {
            range.Property(x => x.Start)
                .HasColumnName("start_at")
                .IsRequired();

            range.Property(x => x.End)
                .HasColumnName("end_at")
                .IsRequired();

            range.Property<uint>("Version")
                .HasColumnName("xmin")
                .IsRowVersion();
        });

        builder.Navigation(x => x.Range)
            .IsRequired();

        builder.Property<uint>("Version")
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.Ignore(x => x.DomainEvents);

        builder.HasIndex(x => x.ResourceId);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.CreatedAt);
    }
}