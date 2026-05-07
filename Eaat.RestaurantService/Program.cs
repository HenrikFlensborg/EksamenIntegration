using Eaat.RestaurantService.Messaging;
using Eaat.RestaurantService.Persistence;
using Eaat.RestaurantService.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var orderServiceUrl = "http://localhost:5009";

builder.Services.AddHttpClient<OrderServiceClient>(client =>
{
    client.BaseAddress = new Uri(orderServiceUrl);
})
.AddResilienceHandler("EksamenPipeline", pipelineBuilder =>
{
    pipelineBuilder.AddRetry(new HttpRetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromSeconds(2),
        BackoffType = DelayBackoffType.Constant
    });
    pipelineBuilder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
    {
        MinimumThroughput = 3, 
        FailureRatio = 0.9,    
        SamplingDuration = TimeSpan.FromSeconds(10),
        BreakDuration = TimeSpan.FromSeconds(15) 
    });
    pipelineBuilder.AddTimeout(TimeSpan.FromSeconds(4));
});

builder.Services.AddDbContext<RestaurantContext>(options =>
    options.UseInMemoryDatabase("RestaurantDb"));

builder.Services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
builder.Services.AddHostedService<OrderPlacedConsumer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Eaat RestaurantService API");
    });
}

app.UseAuthorization();
app.MapControllers();

app.Run();