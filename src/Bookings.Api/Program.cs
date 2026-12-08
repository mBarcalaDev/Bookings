using Bookings.Application;
using Bookings.Infrastructure;
using Bookings.Infrastructure.Messaging;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Bookings")
    ?? throw new InvalidOperationException(
        "Bookings connection string is missing."));
builder.Services.AddMessaging(
    builder.Configuration["RabbitMq:Host"]
    ?? throw new InvalidOperationException(
        "RabbitMQ host is missing."),
    builder.Configuration["RabbitMq:Username"]
    ?? throw new InvalidOperationException(
        "RabbitMQ username is missing."),
    builder.Configuration["RabbitMq:Password"]
    ?? throw new InvalidOperationException(
        "RabbitMQ password is missing."));
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
