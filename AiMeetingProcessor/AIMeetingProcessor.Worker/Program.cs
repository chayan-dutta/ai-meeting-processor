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
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// -------------------------------------
// Configuration Binding
// -------------------------------------

builder.Services.Configure<StoragePaths>(
    builder.Configuration.GetSection("StoragePaths"));

builder.Services.Configure<TranscriptionOptions>(
    builder.Configuration.GetSection("Transcription"));

// -------------------------------------
// Database connection (PostgreSQL with Entity Framework Core)
// -------------------------------------

builder.Services.AddDbContext<MomGeneratorDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// -------------------------------------
// Logging (default is fine for MVP)
// -------------------------------------

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// -------------------------------------
// HttpClient (for Ollama)
// -------------------------------------

builder.Services.AddHttpClient<ISummarizer, OllamaSummarizer>(client =>
{
    client.BaseAddress = new Uri("http://localhost:11434");
    client.Timeout = TimeSpan.FromMinutes(5);
});

// -------------------------------------
// Dependency Injection
// -------------------------------------

builder.Services.AddSingleton<IFileHandler, FileHandler>();
builder.Services.AddSingleton<IAudioExtractor, FfmpegAudioExtractor>();
builder.Services.AddSingleton<ITranscriber, WhisperTranscriber>();

builder.Services.AddSingleton<IPipelineOrchestrator, PipelineOrchestrator>();

builder.Services.AddScoped<IMeetingJobRepository, MeetingJobRepository>();

// -------------------------------------
// Background Service
// -------------------------------------

builder.Services.AddHostedService<FileWatcherService>();

// -------------------------------------
// Build App
// -------------------------------------

var app = builder.Build();

// -------------------------------------
// Middleware Pipeline
// -------------------------------------

app.UseHttpsRedirection();

app.Run();