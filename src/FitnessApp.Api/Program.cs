using System.Threading.Channels;
using FitnessApp.Core.DTOs;
using FitnessApp.Infrastructure.Data;
using FitnessApp.Infrastructure.Import;
using FitnessApp.Infrastructure.Redis;
using FitnessApp.Infrastructure.Strava;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Prometheus;
using Serilog;
using Serilog.Formatting.Compact;
using StackExchange.Redis;

// --- Serilog bootstrap logger (used before host is built) ---
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // --- Serilog ---
    builder.Host.UseSerilog((ctx, services, config) =>
    {
        config.ReadFrom.Configuration(ctx.Configuration)
              .ReadFrom.Services(services)
              .Enrich.FromLogContext()
              .Enrich.WithProperty("Application", "FitnessApp.Api");

        if (ctx.HostingEnvironment.IsProduction())
            config.WriteTo.Console(new CompactJsonFormatter());   // JSON for K8s log aggregation
        else
            config.WriteTo.Console();                              // human-readable in dev
    });

    // --- Controllers ---
    builder.Services.AddControllers()
        .AddJsonOptions(o =>
        {
            o.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    // --- ProblemDetails (RFC 7807) ---
    builder.Services.AddProblemDetails();

    // --- CORS ---
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? [];

    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            var origins = allowedOrigins.Length > 0
                ? allowedOrigins
                : ["http://localhost:5173"];          // dev fallback

            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
    });

    // --- PostgreSQL via EF Core ---
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    // --- Redis ---
    var redisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
    builder.Services.AddSingleton<IConnectionMultiplexer>(
        ConnectionMultiplexer.Connect(redisConnectionString));
    builder.Services.AddSingleton<IRedisService, RedisService>();

    // --- Strava API client (typed HttpClient) ---
    builder.Services.AddHttpClient<IStravaApiClient, StravaApiClient>();

    // --- Import queue + background processor ---
    builder.Services.AddSingleton(Channel.CreateBounded<ImportJob>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    }));
    builder.Services.AddHostedService<ImportBackgroundService>();

    var app = builder.Build();

    // --- Global exception handler (RFC 7807 ProblemDetails) ---
    app.UseExceptionHandler(errApp =>
    {
        errApp.Run(async ctx =>
        {
            var feature = ctx.Features.Get<IExceptionHandlerFeature>();
            var ex = feature?.Error;

            var logger = ctx.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", ctx.Request.Method, ctx.Request.Path);

            ctx.Response.ContentType = "application/problem+json";
            ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = app.Environment.IsDevelopment() ? ex?.Message : null,
                Instance = ctx.Request.Path
            };

            await ctx.Response.WriteAsJsonAsync(problem);
        });
    });

    // --- Prometheus HTTP metrics ---
    app.UseHttpMetrics();

    // --- CORS ---
    app.UseCors();

    // --- Auto-run migrations on startup ---
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    app.MapControllers();
    app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
    app.MapMetrics(); // GET /metrics — Prometheus scrape endpoint

    app.Run();
}
catch (Exception ex) when (ex is not OperationCanceledException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
