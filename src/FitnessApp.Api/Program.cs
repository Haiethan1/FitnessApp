using System.Threading.Channels;
using FitnessApp.Core.DTOs;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Import;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava;
using Microsoft.EntityFrameworkCore;
using Prometheus;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// PostgreSQL via EF Core
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Redis
var redisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConnectionString));
builder.Services.AddSingleton<IRedisService, RedisService>();

// Strava API client (typed HttpClient)
builder.Services.AddHttpClient<IStravaApiClient, StravaApiClient>();

// Import queue + background processor
builder.Services.AddSingleton(Channel.CreateBounded<ImportJob>(new BoundedChannelOptions(100)
{
    FullMode = BoundedChannelFullMode.Wait
}));
builder.Services.AddHostedService<ImportBackgroundService>();

var app = builder.Build();

// Prometheus HTTP metrics middleware (must be before MapControllers)
app.UseHttpMetrics();

// Auto-run migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapMetrics(); // exposes GET /metrics for Prometheus

app.Run();
