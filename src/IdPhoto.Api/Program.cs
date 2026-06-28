using IdPhoto.Api.Data;
using IdPhoto.Api.Quality;
using IdPhoto.Api.Storage;
using IdPhoto.Processing;
using Microsoft.EntityFrameworkCore;
using Serilog.Events;
using Serilog;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalWeb", policy =>
    {
        policy.WithOrigins(
                "https://localhost:7193",
                "http://localhost:5121")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddDbContext<IdPhotoDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("IdPhoto"));
});
builder.Services.Configure<PhotoStorageOptions>(builder.Configuration.GetSection("PhotoStorage"));
builder.Services.AddSingleton<IPhotoStorage, LocalPhotoStorage>();
builder.Services.AddSingleton<IPhotoPreviewGenerator, SkiaPhotoPreviewGenerator>();
builder.Services.AddSingleton<IPhotoQualityAnalyzer, SkiaPhotoQualityAnalyzer>();
builder.Services.AddSingleton<IPhotoQualityWarningEvaluator, PhotoQualityWarningEvaluator>();

var app = builder.Build();

await app.ApplyDevelopmentMigrationsAsync();

app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, elapsed, exception) =>
    {
        if (exception is not null || httpContext.Response.StatusCode >= 500)
        {
            return LogEventLevel.Error;
        }

        return httpContext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            ? LogEventLevel.Information
            : LogEventLevel.Verbose;
    };
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("LocalWeb");
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
