using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using AIMeetingProcessor.Worker.Application;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using AIMeetingProcessor.Worker.Infrastructure.Audio;
using AIMeetingProcessor.Worker.Infrastructure.DbRepositories;
using AIMeetingProcessor.Worker.Infrastructure.FileHandling;
using AIMeetingProcessor.Worker.Infrastructure.JobDatabaseContext;
using AIMeetingProcessor.Worker.Infrastructure.Summarization;
using AIMeetingProcessor.Worker.Infrastructure.Transcription;
using AIMeetingProcessor.Worker.Services;
using AIMeetingProcessor.Worker.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// Configuration Binding
// =====================================================

builder.Services.Configure<StoragePaths>(
    builder.Configuration.GetSection("StoragePaths"));

builder.Services.Configure<TranscriptionOptions>(
    builder.Configuration.GetSection("Transcription"));

// Add OllamaSettings configuration
builder.Services.Configure<OllamaSettings>(
    builder.Configuration.GetSection("OllamaSettings"));

// =====================================================
// Database Connection (PostgreSQL with Entity Framework Core)
// =====================================================

builder.Services.AddDbContext<MomGeneratorDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// =====================================================
// Logging
// =====================================================

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// =====================================================
// Controllers and API Support
// =====================================================

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AI Meeting Processor API",
        Version = "v1.0.0",
        Description = "API for processing meeting recordings, extracting transcripts, and generating summaries using AI"
    });

    // XML Comments Documentation
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// =====================================================
// CORS Configuration
// =====================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", corsBuilder =>
    {
        corsBuilder.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// =====================================================
// HttpClient (for Ollama)
// =====================================================

builder.Services.AddHttpClient<ISummarizer, OllamaSummarizer>((serviceProvider, client) =>
{
    var ollamaSettings = serviceProvider
        .GetRequiredService<IOptions<OllamaSettings>>()
        .Value;

    client.BaseAddress = new Uri(ollamaSettings.ApiEndpoint);
    client.Timeout = TimeSpan.FromSeconds(ollamaSettings.TimeoutSeconds);
});

// =====================================================
// Dependency Injection
// =====================================================

builder.Services.AddScoped<IFileHandler, FileHandler>();
builder.Services.AddScoped<IAudioExtractor, FfmpegAudioExtractor>();
builder.Services.AddScoped<ITranscriber, WhisperTranscriber>();
builder.Services.AddScoped<IPipelineOrchestrator, PipelineOrchestrator>();
builder.Services.AddScoped<IMeetingJobRepository, MeetingJobRepository>();

// =====================================================
// Background Service
// =====================================================

builder.Services.AddHostedService<FileWatcherService>();

// =====================================================
// Build Application
// =====================================================

var app = builder.Build();

// =====================================================
// Database Migration (Auto-apply on startup)
// =====================================================

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<MomGeneratorDbContext>();
    
    try
    {
        dbContext.Database.Migrate();
        app.Logger.LogInformation("Database migration completed successfully");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database migration failed");
    }
}

// =====================================================
// Middleware Pipeline
// =====================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

// =====================================================
// Map Controllers
// =====================================================

app.MapControllers();

// =====================================================
// Run Application
// =====================================================

app.Run();