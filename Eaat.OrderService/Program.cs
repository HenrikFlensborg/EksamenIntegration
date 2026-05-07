using Eaat.OrderService.Messaging;
using Eaat.OrderService.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
builder.Services.AddHostedService<ClaimWorker>();
builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddOpenApi();

// In-Memory Database til OrderService
builder.Services.AddDbContext<OrderContext>(options =>
    options.UseInMemoryDatabase("OrderDb"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Eaat OrderService API");
    });
}

app.UseAuthorization();
app.MapControllers();

app.Run();
